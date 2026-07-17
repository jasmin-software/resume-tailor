using System.ClientModel;
using System.Text.Json;

using Azure.AI.Projects;

using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

using OpenAI;
using OpenAI.Embeddings;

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

var embeddingClient =
    client.GetEmbeddingClient("openai/text-embedding-3-small");

// TODO: If it is the same as the existing resume, skip (by using the computed sha256)
var resumeString = ResumeProcessor.ReadResume("input/JasminGoh.pdf");

// via LLM (NOTE: empty fields are empty list)
// var agentResponse = await resumeAgent.RunAsync(resumeString);
// Resume parsedResume = JsonSerializer.Deserialize<Resume>(agentResponse.Text, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

// or locally (NOTE: empty fields are null)
var resumeJson = File.ReadAllText("output/resume.json");
Resume parsedResume = JsonSerializer.Deserialize<Resume>(resumeJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

var resumeChunks = ResumeProcessor.ConvertToChunk(parsedResume);
if (!File.Exists("output/resumeChunks.json"))
    await File.WriteAllTextAsync("output/resumeChunks.json", JsonSerializer.Serialize(resumeChunks));


if (!File.Exists("output/resumeEmbeddings.json"))
{
    var texts = resumeChunks
        .Select(c => c.Content)
        .ToList();

    OpenAIEmbeddingCollection embeddings = embeddingClient.GenerateEmbeddings(texts);

    var idToVectorMap = resumeChunks
        .Select((chunk, index) => new { chunk.ChunkId, Index = index })
        .ToDictionary(
            x => x.ChunkId,
            x => embeddings[x.Index].ToFloats().ToArray()
        );

    await File.WriteAllTextAsync("output/resumeEmbeddings.json", JsonSerializer.Serialize(idToVectorMap));
}

// ======================================================================





var jdAgent = client.GetChatClient(model).AsIChatClient().AsAIAgent(options: new ChatClientAgentOptions
{
    Name = "JobDescriptionParser", // instruction to not fill in blanks if info isn't present (consider failing it)
    ChatOptions = new()
    {
        ResponseFormat = ChatResponseFormat.ForJsonSchema<JobDescription>()
    }
});

// Console.WriteLine($"\nReceived complete response from agent: {jdReponse}\n");

// Manually put structured output into json files 

// ============== Convert structured output into chunks
// ==================== Resume
// string resumeJsonString = File.ReadAllText("resume.json");
// Resume resumeJson = JsonSerializer.Deserialize<Resume>(resumeJsonString, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
// var resumeChunks = new List<ResumeEmbeddingChunk>();
// if (resumeJson != null)
// {
//     resumeChunks.Add(new()
//     {
//         Id = Guid.NewGuid().ToString(),
//         Section = "Summary",
//         Text = resumeJson.Summary
//     });
//     foreach (var skill in resumeJson.Skills)
//     {
//         resumeChunks.Add(new()
//         {
//             Id = Guid.NewGuid().ToString(),
//             Section = "Skill",
//             Text = skill
//         });
//     }

//     foreach (var job in resumeJson.WorkExperience)
//     {
//         foreach (var responsibility in job.Responsibilities)
//         {
//             resumeChunks.Add(new()
//             {
//                 Id = Guid.NewGuid().ToString(),
//                 Section = "WorkExperience | " + job.Position + " | " + job.Company,
//                 Text = responsibility
//             });
//         }
//     }
// }
// Console.Write("");

string jdJsonString = File.ReadAllText("jd.json");

JobDescription jobDescriptionJson = JsonSerializer.Deserialize<JobDescription>(jdJsonString, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
var jdChunk = new List<JobRequirementChunk>();
if (jobDescriptionJson != null)
{
    // Summary
    jdChunk.Add(new()
    {
        Id = Guid.NewGuid().ToString(),
        Section = "Summary",
        Text = jobDescriptionJson.Summary
    });

    // Responsibilities
    foreach (var responsibility in jobDescriptionJson.Responsibilities)
    {
        jdChunk.Add(new()
        {
            Id = Guid.NewGuid().ToString(),
            Section = "Responsibility",
            Text = responsibility
        });
    }

    // Required Qualifications
    foreach (var qualification in jobDescriptionJson.RequiredQualifications)
    {
        jdChunk.Add(new()
        {
            Id = Guid.NewGuid().ToString(),
            Section = "Required Qualification",
            Text = qualification
        });
    }

    // Preferred Qualifications
    foreach (var qualification in jobDescriptionJson.PreferredQualifications)
    {
        jdChunk.Add(new()
        {
            Id = Guid.NewGuid().ToString(),
            Section = "Preferred Qualification",
            Text = qualification
        });
    }

    // Skills
    // foreach (var skill in jobDescriptionJson.Skills)
    // {
    //     resumeChunks.Add(new()
    //     {
    //         Id = Guid.NewGuid().ToString(),
    //         Section = "Skill",
    //         Text = skill
    //     });
    // }
}


// ============== Store chunks into json files
// ==================== Resume
// if (!File.Exists("/Users/jasmin/Desktop/resume-tailor/parser/resumeEmbeddings.json"))
// {
//     var texts = resumeChunks
//         .Select(c => c.Text)
//         .ToList();

//     OpenAIEmbeddingCollection response2 = embeddingClient.GenerateEmbeddings(texts);
//     int i = 0;
//     foreach (OpenAIEmbedding embedding in response2)
//     {
//         resumeChunks[i].Vector = embedding.ToFloats().ToArray();
//         i++;
//     }

//     var json12 = JsonSerializer.Serialize(resumeChunks);

//     await File.WriteAllTextAsync("resumeEmbeddings.json", json12);
// }


// ==================== JD
if (!File.Exists("/Users/jasmin/Desktop/resume-tailor/parser/jobEmbeddings.json"))
{
    var jdTexts = jdChunk
        .Select(c => c.Text)
        .ToList();

    OpenAIEmbeddingCollection response3 = embeddingClient.GenerateEmbeddings(jdTexts);
    int j = 0;
    foreach (OpenAIEmbedding embedding in response3)
    {
        jdChunk[j].Vector = embedding.ToFloats().ToArray();
        j++;
    }

    var json1 = JsonSerializer.Serialize(jdChunk);

    await File.WriteAllTextAsync("jobEmbeddings.json", json1);
}




// TODO: Load from JSON

var json = await File.ReadAllTextAsync("resumeEmbeddings.json");

// TODO: BUG: not picking up vectors
var resumeChunks2 =
    JsonSerializer.Deserialize<List<ResumeChunk>>(json)!;


var json2 = await File.ReadAllTextAsync("jobEmbeddings.json");

var jdChunks2 =
    JsonSerializer.Deserialize<List<ResumeChunk>>(json2)!;

// TODO: Get the cosine calculation


// TODO: Loop over JD chunk and see if there's any match with points on resume 
// foreach (var requirement in job.Requirements)
// {
//     var matches = resumeChunks
//         .Select(chunk => new 
//         {
//             Chunk = chunk,
//             Score = CosineSimilarity(
//                 requirement.Embedding,
//                 chunk.Embedding)
//         })
//         .OrderByDescending(x => x.Score)
//         .Take(3);
// }

// var matchesPerRequirement = new Dictionary<string, List<(ResumeChunk Chunk, double Score)>>();
// foreach (var requirement in jdChunks2)
// {
//     var topMatches = resumeChunks2.Select(chunk =>
//     (
//         Chunk: chunk,
//         Score: CalculateCosineSimilarity(requirement.Vector, chunk.Vector)
//     ))
//     .OrderByDescending(Results => Results.Score)
//     .Take(3)
//     .ToList();


//     matchesPerRequirement.Add(requirement.ChunkId, topMatches);
// }

Console.WriteLine("");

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



public class JobRequirementChunk
{
    public string Id { get; set; } = "";
    public string Section { get; set; } = "";
    public string Text { get; set; } = "";
    public float[] Vector { get; set; } = [];
}






