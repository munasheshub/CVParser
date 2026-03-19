using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CVParser.Presentation.Models;

public class ParsedCV
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CVDocumentId { get; set; }
    
    // Personal Information
    public PersonalInfo Personal { get; set; } = new();
    
    // Standard Categories
    public List<Education> Education { get; set; } = new();
    public List<WorkExperience> WorkExperience { get; set; } = new();
    public List<string> Skills { get; set; } = new();
    public List<string> Languages { get; set; } = new();
    public List<Certification> Certifications { get; set; } = new();
    public List<Project> Projects { get; set; } = new();
    
    // Links and Online Presence
    public ContactLinks Links { get; set; } = new();
    
    // Dynamic Categories (learned from CVs)
    [NotMapped]
    public Dictionary<string, List<string>> DynamicCategories { get; set; } = new();
    
    public DateTime ParsedAt { get; set; } = DateTime.UtcNow;
    public double ConfidenceScore { get; set; }
}