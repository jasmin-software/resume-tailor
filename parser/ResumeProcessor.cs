using System.Text;

using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

public class ResumeProcessor
{

    public static string ReadResume(string filename)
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

    public static List<ResumeChunk> ConvertToChunk(Resume resume)
    {
        var result = new List<ResumeChunk>();
        if (resume != null)
        {
            result.Add(new()
            {
                ChunkId = Guid.NewGuid().ToString(),
                ResumeId = resume.Id,
                Section = "Summary",
                Content = resume.Summary
            });
            foreach (var skill in resume.Skills)
            {
                result.Add(new()
                {
                    ChunkId = Guid.NewGuid().ToString(),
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
                        ChunkId = Guid.NewGuid().ToString(),
                        ResumeId = resume.Id,
                        Section = job.Position + " at " + job.Company,
                        Content = responsibility
                    });
                }
            }
        }
        return result;
    }
}

public class ResumeChunk
{
    public string ChunkId { get; set; } = "";
    public string ResumeId { get; set; } = "";
    public string Section { get; set; } = "";
    public string Content { get; set; } = "";
}