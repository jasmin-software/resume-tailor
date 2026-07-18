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
        // via LLM (NOTE: empty fields are empty list)
        var agentResponse = await agent.RunAsync(jdString);
        JobDescription parsedJd = JsonSerializer.Deserialize<JobDescription>(agentResponse.Text, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

        // or locally (NOTE: empty fields are null)
        // var jdJson = File.ReadAllText("output/jd.json");
        // JobDescription parsedJd = JsonSerializer.Deserialize<JobDescription>(jdJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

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
                ChunkId = Guid.NewGuid().ToString(),
                Section = "Summary",
                Content = jd.Summary
            });

            // Responsibilities
            foreach (var responsibility in jd.Responsibilities)
            {
                result.Add(new()
                {
                    ChunkId = Guid.NewGuid().ToString(),
                    Section = "Responsibility",
                    Content = responsibility
                });
            }

            // Required Qualifications
            foreach (var qualification in jd.RequiredQualifications)
            {
                result.Add(new()
                {
                    ChunkId = Guid.NewGuid().ToString(),
                    Section = "Required Qualification",
                    Content = qualification
                });
            }

            // Preferred Qualifications
            foreach (var qualification in jd.PreferredQualifications)
            {
                result.Add(new()
                {
                    ChunkId = Guid.NewGuid().ToString(),
                    Section = "Preferred Qualification",
                    Content = qualification
                });
            }

            // Skills
            foreach (var skill in jd.Skills)
            {
                result.Add(new()
                {
                    ChunkId = Guid.NewGuid().ToString(),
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
        if (!File.Exists("output/jdEmbeddings.json"))
        {
            var texts = jdChunks
                .Select(c => c.Content)
                .ToList();

            OpenAIEmbeddingCollection embeddings = embeddingClient.GenerateEmbeddings(texts);

            var idToVectorMap = jdChunks
                .Select((chunk, index) => new { chunk.ChunkId, Index = index })
                .ToDictionary(
                    x => x.ChunkId,
                    x => embeddings[x.Index].ToFloats().ToArray()
                );

            await File.WriteAllTextAsync("output/resumeEmbeddings.json", JsonSerializer.Serialize(idToVectorMap));
        }
    }


    public class JobDescriptionChunk
    {
        public string ChunkId { get; set; } = "";
        public string JobDescriptionId { get; set; } = "";
        public string Section { get; set; } = "";
        public string Content { get; set; } = "";
    }

}