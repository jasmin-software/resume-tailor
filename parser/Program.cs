using System.ClientModel;
using System.Text.Json;
using Azure.AI.Projects;
using Microsoft.Agents.AI;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.AI;
using OpenAI;
using OpenAI.Chat;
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

EmbeddingClient embeddingClient =
    client.GetEmbeddingClient("openai/text-embedding-3-small");

// OpenAIEmbeddingCollection response =
//     embeddingClient.GenerateEmbeddings(new List<string> {"What is the largest city in France?"});

// foreach (OpenAIEmbedding embedding in response){
//     ReadOnlyMemory<float> vector = embedding.ToFloats();
//     int length = vector.Length;
//     Console.Write($"data[{embedding.Index}]: length={length}, ");
//     Console.Write($"[{vector.Span[0]}, {vector.Span[1]}, ..., ");
//     Console.WriteLine($"{vector.Span[length - 2]}, {vector.Span[length - 1]}]");
// }

var resumeAgent = client.GetChatClient(model).AsIChatClient().AsAIAgent(options: new ChatClientAgentOptions
{
    Name = "ResumeParser", // instruction to not fill in blanks if info isn't present (consider failing it)
    ChatOptions = new ()
    {
        ResponseFormat = ChatResponseFormat.ForJsonSchema<Resume>()
    }
});



// DONE: Parse resume [[by LLM, see resume.json]]





var jdAgent = client.GetChatClient(model).AsIChatClient().AsAIAgent(options: new ChatClientAgentOptions
{
    Name = "JobDescriptionParser", // instruction to not fill in blanks if info isn't present (consider failing it)
    ChatOptions = new ()
    {
        ResponseFormat = ChatResponseFormat.ForJsonSchema<JobDescription>()
    }
});

// Console.WriteLine($"\nReceived complete response from agent: {jdReponse}\n");
// DONE: Parse Job Description

// parse resume.json

string resumeJsonString = File.ReadAllText("resume.json");
Resume resumeJson = JsonSerializer.Deserialize<Resume>(resumeJsonString, new JsonSerializerOptions{PropertyNameCaseInsensitive = true}) !;
var resumeChunks = new List<ResumeEmbeddingChunk>();
if (resumeJson != null)
{
    resumeChunks.Add(new()
    {
        Id = Guid.NewGuid().ToString(),
        Section = "Summary",
        Text = resumeJson.Summary
    });
    foreach (var skill in resumeJson.Skills)
    {
        resumeChunks.Add(new()
        {
            Id = Guid.NewGuid().ToString(),
            Section = "Skill",
            Text = skill
        });
    }

    foreach (var job in resumeJson.WorkExperience)
    {
        foreach (var responsibility in job.Responsibilities)
        {
            resumeChunks.Add(new()
            {
                Id = Guid.NewGuid().ToString(),
                Section = "WorkExperience | " + job.Position + " | " + job.Company,
                Text = responsibility
            });
        }
    }
}
Console.Write("");

string jdJsonString = File.ReadAllText("jd.json");

JobDescription jobDescriptionJson = JsonSerializer.Deserialize<JobDescription>(jdJsonString, new JsonSerializerOptions{PropertyNameCaseInsensitive = true} ) !;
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
    foreach (var skill in jobDescriptionJson.Skills)
    {
        resumeChunks.Add(new()
        {
            Id = Guid.NewGuid().ToString(),
            Section = "Skill",
            Text = skill
        });
    }
}

if (!File.Exists("/Users/jasmin/Desktop/resume-tailor/parser/resumeEmbeddings.json"))
{
    var texts = resumeChunks
        .Select(c => c.Text)
        .ToList();

    OpenAIEmbeddingCollection response2 = embeddingClient.GenerateEmbeddings(texts);
    int i = 0;
    foreach (OpenAIEmbedding embedding in response2){
        resumeChunks[i].Vector = embedding.ToFloats().ToArray();
        i++;
    }

    var json = JsonSerializer.Serialize(resumeChunks);

    await File.WriteAllTextAsync("resumeEmbeddings.json", json);
}


//========== JD===========
if (!File.Exists("/Users/jasmin/Desktop/resume-tailor/parser/jobEmbeddings.json"))
{
    var jdTexts = jdChunk
        .Select(c => c.Text)
        .ToList();

    OpenAIEmbeddingCollection response3 = embeddingClient.GenerateEmbeddings(jdTexts);
    int j = 0;
    foreach (OpenAIEmbedding embedding in response3){
        jdChunk[j].Vector = embedding.ToFloats().ToArray();
        j++;
    }

    var json1 = JsonSerializer.Serialize(jdChunk);

    await File.WriteAllTextAsync("jobEmbeddings.json", json1);
}

// TODO: Load from JSON

// Get the cosine calculation



public class ResumeEmbeddingChunk
{
    public string Id { get; set; } = "";
    public string Section { get; set; } = "";
    public string Text { get; set; } = "";

    public float[] Vector { get; set; } = [];
}

public class JobRequirementChunk
{
    public string Id { get; set; } = "";
    public string  Section { get; set; } = "";
    public string Text { get; set; } = "";
    public float[] Vector { get; set; } = [];
}

// TODO: Create a new chunk for job description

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


// TODO: Pass each section into embedding model

