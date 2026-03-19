namespace CVParser.Presentation.Models;

public class WorkExperience
{
    public int Id { get; set; }
    public string Company { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string StartDate { get; set; } = string.Empty;
    public string EndDate { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public List<string> Responsibilities { get; set; } = new();
    public List<string> Achievements { get; set; } = new();
}