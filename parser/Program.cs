using System.ClientModel;
using System.Text.Json;
using Azure.AI.Projects;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI;
using ChatResponseFormat = Microsoft.Extensions.AI.ChatResponseFormat;

var builder = WebApplication.CreateBuilder(args);

string githubToken = builder.Configuration["GitHub:Token"]
    ?? throw new InvalidOperationException("GitHub:Token is not set.");
string endpoint = builder.Configuration["GitHub:ApiEndpoint"] ?? "https://models.github.ai/inference";
string model = builder.Configuration["GitHub:Model"] ?? "openai/gpt-4o-mini";
string embeddingEndpoint = builder.Configuration["GitHub:EmbeddingEndpoint"] ?? "https://models.github.ai/inference/embeddings";
string embeddingModel = builder.Configuration["GitHub:EmbeddingModel"] ?? "openai/text-embedding-3-small";

OpenAIClient client = new(
    new ApiKeyCredential(githubToken),
    new OpenAIClientOptions
    {
        Endpoint = new Uri(endpoint)
    });

var resumeAgent = client.GetChatClient(model)
    .AsIChatClient()
    .AsAIAgent(options: new ChatClientAgentOptions
    {
        Name = "ResumeParser",
        ChatOptions = new()
        {
            ResponseFormat = ChatResponseFormat.ForJsonSchema<Resume>(),
            Temperature = 0.0f,
            Instructions = """
                Extract the candidate's resume information into the requested JSON schema. 
                If specific information is missing from the source text, 
                do NOT invent data or fill in blanks with placeholder values; 
                leave those fields null or empty.
                """
        }
    });

var jobDescriptionAgent = client.GetChatClient(model)
    .AsIChatClient()
    .AsAIAgent(options: new ChatClientAgentOptions
    {
        Name = "JobDescriptionParser",
        ChatOptions = new()
        {
            ResponseFormat = ChatResponseFormat.ForJsonSchema<JobDescription>(),
            Temperature = 0.0f,
            Instructions = """
                Extract the job description information into the requested JSON schema. 
                If specific information is missing from the source text, 
                do NOT invent data or fill in blanks with placeholder values; 
                leave those fields empty.
                """
        }
    });

var embeddingClient =
    client.GetEmbeddingClient("openai/text-embedding-3-small");

await ResumeProcessor.Process("input/JasminGoh.pdf", resumeAgent, embeddingClient);

await JobDescriptionProcessor.Process(await File.ReadAllTextAsync("input/jd.txt"), jobDescriptionAgent, embeddingClient);

var resumeChunkJson = await File.ReadAllTextAsync("output/resumeChunks.json");
var resumeChunks = JsonSerializer.Deserialize<List<ResumeChunk>>(resumeChunkJson)!;
var resumeEmbeddingJson = await File.ReadAllTextAsync("output/resumeEmbeddings.json");
var resumeEmbeddings = JsonSerializer.Deserialize<List<ResumeEmbedding>>(resumeEmbeddingJson);

var jdChunkJson = await File.ReadAllTextAsync("output/jdChunks.json");
var jdChunks = JsonSerializer.Deserialize<List<JobDescriptionProcessor.JobDescriptionChunk>>(jdChunkJson)!;
var jdEmbeddingJson = await File.ReadAllTextAsync("output/jdEmbeddings.json");
var jdEmbeddings = JsonSerializer.Deserialize<List<JobDescriptionProcessor.JobDescriptionEmbedding>>(jdEmbeddingJson);

var resumeEmbeddingLookup = resumeEmbeddings!
    .ToDictionary(e => e.ChunkId);

var jdEmbeddingLookup = jdEmbeddings!
    .ToDictionary(e => e.ChunkId);

var matchesPerRequirement = new Dictionary<string, List<(ResumeChunk Chunk, double Score)>>();

foreach (var jdChunk in jdChunks)
{
    var jdVector = jdEmbeddingLookup[jdChunk.ChunkId].Vectors;

    var topMatches = resumeChunks
        .Select(resumeChunk =>
        {
            var resumeVector = resumeEmbeddingLookup[resumeChunk.ChunkId].Vectors;

            return (
                Chunk: resumeChunk,
                Score: CalculateCosineSimilarity(
                    jdVector.ToArray(),
                    resumeVector.ToArray())
            );
        })
        .OrderByDescending(x => x.Score)
        .Take(3)
        .ToList();

    matchesPerRequirement[jdChunk.Content] = topMatches;
}

Console.WriteLine();

static double CalculateCosineSimilarity(float[] vectorA, float[] vectorB)
{
    if (vectorA.Length != vectorB.Length)
        throw new ArgumentException("Vectors must be the same length.");

    double dotProduct = 0;
    double magnitudeA = 0;
    double magnitudeB = 0;

    for (int index = 0; index < vectorA.Length; index++)
    {
        dotProduct += vectorA[index] * vectorB[index];
        magnitudeA += Math.Pow(vectorA[index], 2);
        magnitudeB += Math.Pow(vectorB[index], 2);
    }

    magnitudeA = Math.Sqrt(magnitudeA);
    magnitudeB = Math.Sqrt(magnitudeB);

    if (magnitudeA == 0 || magnitudeB == 0)
        return 0; // Prevent division by zero

    return dotProduct / (magnitudeA * magnitudeB);
}










