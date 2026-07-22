using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Microsoft.Agents.AI;
using OpenAI.Embeddings;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

public class ResumeProcessor
{
    public static async Task Process(string filename, AIAgent agent, EmbeddingClient embeddingClient)
    {
        // TODO: If it is the same as the existing resume, skip (by using the computed sha256)
        string resumeString = Read(filename);

        Resume resume = await Parse(resumeString, agent);

        var resumeChunks = await ConvertToChunk(resume);

        await GetEmbedding(resumeChunks, embeddingClient);
    }

    private static string Read(string filename)
    {
        var result = new StringBuilder();
        using (var pdf = PdfDocument.Open(filename))
        {
            foreach (var page in pdf.GetPages())
            {
                var text = ContentOrderTextExtractor.GetText(page);
                result.Append(text);
            }
        }
        return result.ToString();
    }

    private async static Task<Resume> Parse(string resumeString, AIAgent agent)
    {
        // via LLM (NOTE: empty fields are empty list)
        // TODO: Bug: date issue? cannot parse. Compare with resume.json
        // var agentResponse = await agent.RunAsync(resumeString);
        // Resume parsedResume = JsonSerializer.Deserialize<Resume>(agentResponse.Text, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

        // or locally (NOTE: empty fields are null)
        var resumeJson = File.ReadAllText("output/resume.json");
        Resume parsedResume = JsonSerializer.Deserialize<Resume>(resumeJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

        return parsedResume;
    }

    private async static Task<List<ResumeChunk>> ConvertToChunk(Resume resume)
    {
        var result = new List<ResumeChunk>();
        if (resume != null)
        {
            result.Add(new()
            {
                ChunkId = Guid.NewGuid(),
                ResumeId = resume.Id,
                Section = "Summary",
                Content = resume.Summary
            });
            foreach (var skill in resume.Skills)
            {
                result.Add(new()
                {
                    ChunkId = Guid.NewGuid(),
                    ResumeId = resume.Id,
                    Section = "Skill",
                    Content = skill
                });
            }

            foreach (var job in resume.WorkExperience)
            {
                foreach (var responsibility in job.Responsibilities)
                {
                    result.Add(new()
                    {
                        ChunkId = Guid.NewGuid(),
                        ResumeId = resume.Id,
                        Section = job.Position + " at " + job.Company,
                        Content = responsibility
                    });
                }
            }
        }

        if (!File.Exists("output/resumeChunks.json"))
            await File.WriteAllTextAsync("output/resumeChunks.json", JsonSerializer.Serialize(result));

        return result;
    }

    private async static Task GetEmbedding(List<ResumeChunk> resumeChunks, EmbeddingClient embeddingClient)
    {
        if (File.Exists("output/resumeChunks.json"))
        {
            var resumeChunkJson = await File.ReadAllBytesAsync("output/resumeChunks.json");
            resumeChunks = JsonSerializer.Deserialize<List<ResumeChunk>>(resumeChunkJson)!;
        }
        if (!File.Exists("output/resumeEmbeddings.json"))
        {
            var texts = resumeChunks
                .Select(c => c.Content)
                .ToList();

            OpenAIEmbeddingCollection embeddings = embeddingClient.GenerateEmbeddings(texts);

            var resumeEmbeddings = resumeChunks
                .Select((chunk, index) => new ResumeEmbedding
                {
                    ChunkId = chunk.ChunkId,
                    Vectors = embeddings[index].ToFloats().ToArray()
                })
                .ToList();

            await File.WriteAllTextAsync(
                "output/resumeEmbeddings.json",
                JsonSerializer.Serialize(resumeEmbeddings));
        }
    }
}

public class ResumeChunk
{
    public Guid ChunkId { get; set; } = Guid.Empty;
    public string ResumeId { get; set; } = "";
    public string Section { get; set; } = "";
    public string Content { get; set; } = "";
}

public class ResumeEmbedding
{
    public Guid ChunkId { get; set; } = Guid.Empty;

    public float[] Vectors { get; set; } = [];
}