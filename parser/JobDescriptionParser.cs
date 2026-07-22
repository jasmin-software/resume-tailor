using System.Text.Json;
using Microsoft.Agents.AI;
using OpenAI.Embeddings;

public class JobDescriptionProcessor
{


    public static async Task Process(string input, AIAgent agent, EmbeddingClient embeddingClient)
    {
        JobDescription jd = await Parse(input, agent);

        var jdChunks = await ConvertToChunk(jd);

        await GetEmbedding(jdChunks, embeddingClient);
    }

    private async static Task<JobDescription> Parse(string jdString, AIAgent agent)
    {
        // via LLM (NOTE: empty fields are empty list), get a local copy first
        // var agentResponse = await agent.RunAsync(jdString);
        // JobDescription parsedJd = JsonSerializer.Deserialize<JobDescription>(agentResponse.Text, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

        // or locally (NOTE: empty fields are null)
        var jdJson = File.ReadAllText("output/jd.json");
        JobDescription parsedJd = JsonSerializer.Deserialize<JobDescription>(jdJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

        return parsedJd;
    }

    private async static Task<List<JobDescriptionChunk>> ConvertToChunk(JobDescription jd)
    {
        var result = new List<JobDescriptionChunk>();
        if (jd != null)
        {
            // Summary
            result.Add(new()
            {
                ChunkId = Guid.NewGuid(),
                Section = "Summary",
                Content = jd.Summary
            });

            // Responsibilities
            foreach (var responsibility in jd.Responsibilities)
            {
                result.Add(new()
                {
                    ChunkId = Guid.NewGuid(),
                    Section = "Responsibility",
                    Content = responsibility
                });
            }

            // Required Qualifications
            foreach (var qualification in jd.RequiredQualifications)
            {
                result.Add(new()
                {
                    ChunkId = Guid.NewGuid(),
                    Section = "Required Qualification",
                    Content = qualification
                });
            }

            // Preferred Qualifications
            foreach (var qualification in jd.PreferredQualifications)
            {
                result.Add(new()
                {
                    ChunkId = Guid.NewGuid(),
                    Section = "Preferred Qualification",
                    Content = qualification
                });
            }

            // Skills
            foreach (var skill in jd.Skills)
            {
                result.Add(new()
                {
                    ChunkId = Guid.NewGuid(),
                    Section = "Skill",
                    Content = skill
                });
            }
        }

        if (!File.Exists("output/jdChunks.json"))
            await File.WriteAllTextAsync("output/jdChunks.json", JsonSerializer.Serialize(result));

        return result;
    }

    private async static Task GetEmbedding(List<JobDescriptionChunk> jdChunks, EmbeddingClient embeddingClient)
    {
        if (File.Exists("output/jdChunks.json"))
        {
            var jdChunkJson = await File.ReadAllTextAsync("output/jdChunks.json");
            jdChunks = JsonSerializer.Deserialize<List<JobDescriptionChunk>>(jdChunkJson)!;
        }
        if (!File.Exists("output/jdEmbeddings.json"))
        {
            var texts = jdChunks
                .Select(c => c.Content)
                .ToList();

            OpenAIEmbeddingCollection embeddings = embeddingClient.GenerateEmbeddings(texts);

            var jdEmbeddings = jdChunks
                .Select((chunk, index) => new JobDescriptionEmbedding
                {
                    ChunkId = chunk.ChunkId,
                    Vectors = embeddings[index].ToFloats().ToArray()
                })
                .ToList();

            await File.WriteAllTextAsync(
                "output/jdEmbeddings.json",
                JsonSerializer.Serialize(jdEmbeddings));
        }
    }


    public class JobDescriptionChunk
    {
        public Guid ChunkId { get; set; } = Guid.Empty;
        public string JobDescriptionId { get; set; } = "";
        public string Section { get; set; } = "";
        public string Content { get; set; } = "";
    }

    public class JobDescriptionEmbedding
    {
        public Guid ChunkId { get; set; } = Guid.Empty;

        public float[] Vectors { get; set; } = [];
    }

}