public class Resume
{
    public string Id { get; set; } = string.Empty;
    public PersonalInformation PersonalInformation { get; set; } = new();
    public string Summary { get; set; } = string.Empty;

    public List<WorkExperience> WorkExperience { get; set; } = [];
    public List<Education> Education { get; set; } = [];
    public List<Project> Projects { get; set; } = [];

    public List<string> Skills { get; set; } = [];
    public List<string> Certifications { get; set; } = [];
}

public class PersonalInformation
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string LinkedIn { get; set; } = string.Empty;
    public string GitHub { get; set; } = string.Empty;
    public string Portfolio { get; set; } = string.Empty;
}

public class WorkExperience
{
    public string Company { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;

    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    public bool IsCurrent { get; set; }

    public List<string> Responsibilities { get; set; } = [];
}

public class Education
{
    public string Institution { get; set; } = string.Empty;
    public string Degree { get; set; } = string.Empty;
    public string FieldOfStudy { get; set; } = string.Empty;

    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
}

public class Project
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public List<string> Technologies { get; set; } = [];
    public string Url { get; set; } = string.Empty;
}