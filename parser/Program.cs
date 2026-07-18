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
                leave those fields empty.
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

await JobDescriptionProcessor.Process("""
    Developer Experience | Location | Multiple Locations, United States | Job Number | 200007544-en-1
    City | Multiple Locations | Team | Microsoft Superintelligence
    Country
    United States
    Discipline
    Software Engineering
    Overview
    Microsoft AI is looking for a Member of Technical Staff, Developer Experience to help build the next wave of capabilities of our personalized AI assistant, Copilot. We’re looking for someone who will bring an abundance of positive energy, empathy, and kindness to the team every day, in addition to being highly effective. The right candidate enjoys building world-class consumer experiences and products in a fast-paced environment. You will actively contribute to the development of AI models that are powering our innovative products. You will wear multiple hats and work on engineering, research, and everything in between. Your contributions will span model architecture, data curation, training and inference infrastructures, evaluation protocols, alignment and reinforcement learning from human feedback (RLHF), and many other exciting topics at the cutting edge of AI.  
    Microsoft AI is building foundational models to develop novel responsible and efficient artificial general intelligence. The foundational models require large compute-capacity, and as a Member of Technical Staff, Developer Experience you will play a key role in strengthening the foundation of our machine learning development ecosystem. You’ll be responsible for improving the CI/CD system that powers the entire training codebase, designing and building tools that streamline model training workflows, and enhancing our cloud infrastructure to ensure scalability, reliability, and efficiency. You’ll also help host and optimize models for both inference and data generation use cases, enabling teams to iterate faster and deliver higher-quality results.  
    As a key member of the core engineering team, you will contribute by introducing best practices that drive architectural improvements and shape the roadmap for critical software and hardware components. Your efforts will have a direct impact on achieving business objectives for a diverse user base and will help accelerate the next wave of AI-driven growth and innovation.
    Microsoft AI
    This role is part of Microsoft AI. Our Superintelligence team is a startup-like organization within Microsoft, dedicated to pushing the boundaries of artificial intelligence while maintaining a strong commitment to safety, responsibility, and human values.
    Our mission is to build AI that amplifies human potential and empowers people around the world. We strive to deliver breakthroughs that advance science, education, productivity, and global well-being.
    Thank you!
    We’re also fortunate to partner with incredible product teams giving our models the chance to reach billions of users and create immense positive impact. If you’re a brilliant, highly-ambitious and low ego individual, you’ll fit right in—come and join us as we work on our next generation of models! 
    Starting January 26, 2026, MAI employees are expected to work from a designated Microsoft office at least four days a week if they live within 50 miles (U.S.) or 25 miles (non-U.S., country-specific) of that location. This expectation is subject to local law and may vary by jurisdiction.
    Responsibilities
    Design, implement, and optimize CI/CD pipelines for large-scale ML training workloads. 
    Build developer tools and automation to simplify training and evaluation workflows. 
    Improve and maintain core infrastructure across multi-cloud environments. 
    Deploy and manage model hosting systems for inference and data generation. 
    Collaborate with cross-functional teams to drive best practices in reliability, testability, and performance. 
    Care deeply about conversational AI and its deployment.  
    Actively contribute to the development of AI models that are powering our innovative products.  
    Find a path to get things done despite roadblocks to get your work into the hands of users quickly and iteratively.  
    Enjoy working in a fast-paced, design-driven, product development cycle.  
    Embody our Culture and Values.
    Qualifications
    Required Qualifications: 
    Bachelor’s Degree in Computer Science, or related technical discipline AND 6+ years technical engineering experience with coding in languages including, but not limited to, C, C++, C#, Java, JavaScript, or Python
    OR equivalent experience.
    Preferred Qualifications:
    Bachelor’s Degree in Computer Science or related technical field AND 12+ years technical engineering experience with coding in languages including, but not limited to, C, C++, C#, Java, JavaScript, or Python OR Master’s Degree in Computer Science or related technical field AND 8+ years technical engineering experience with coding in languages including, but not limited to, C, C++, C#, Java, JavaScript, or Python 
    OR equivalent experience.  
    Software Engineering IC5 – The typical base pay range for this role across the U.S. is USD $142,800 – $274,800 per year. There is a different range applicable to specific work locations, within the San Francisco Bay area and New York City metropolitan area, and the base pay range for this role in those locations is USD $188,000 – $304,200 per year.
    Certain roles may be eligible for benefits and other compensation. Find additional benefits and pay information here:
    https://careers.microsoft.com/us/en/us-corporate-pay
    Software Engineering IC4 – The typical base pay range for this role across the U.S. is USD $119,800 – $234,700 per year. There is a different range applicable to specific work locations, within the San Francisco Bay area and New York City metropolitan area, and the base pay range for this role in those locations is USD $160,200 – $261,000 per year.
    Certain roles may be eligible for benefits and other compensation. Find additional benefits and pay information here:
    https://careers.microsoft.com/us/en/us-corporate-pay
    This position will be open for a minimum of 5 days, with applications accepted on an ongoing basis until the position is filled.
    Microsoft is an equal opportunity employer. All qualified applicants will receive consideration for employment without regard to age, ancestry, citizenship, color, family or medical care leave, gender identity or expression, genetic information, immigration status, marital status, medical condition, national origin, physical or mental disability, political affiliation, protected veteran or military status, race, ethnicity, religion, sex (including pregnancy), sexual orientation, or any other characteristic protected by applicable local laws, regulations and ordinances. If you need assistance with religious accommodations and/or a reasonable accommodation due to a disability during the application process, read more about requesting accommodations.
    """, resumeAgent, embeddingClient);


// TODO: Continue here

// var resumeJson = await File.ReadAllTextAsync("output/resumeEmbeddings.json");
// var resumeChunks = JsonSerializer.Deserialize(resumeJson)!;


// var jdJson = await File.ReadAllTextAsync("output/jobEmbeddings.json");
// var jdChunks = JsonSerializer.Deserialize<List<ResumeChunk>>(jdJson)!;

// TODO: Get the cosine calculation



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










