public class JobDescription
{
    public JobInformation JobInformation { get; set; } = new();

    public string Summary { get; set; } = string.Empty;

    public List<string> Responsibilities { get; set; } = [];
    public List<string> RequiredQualifications { get; set; } = [];
    public List<string> PreferredQualifications { get; set; } = [];

    public List<string> Skills { get; set; } = [];
}

public class JobInformation
{
    public string Company { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string EmploymentType { get; set; } = string.Empty; // Full-time, Contract, Internship...
    public string WorkModel { get; set; } = string.Empty; // Remote, Hybrid (x days in office), On-site
}