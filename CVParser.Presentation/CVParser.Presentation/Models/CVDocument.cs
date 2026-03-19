using System.ComponentModel.DataAnnotations;

namespace CVParser.Presentation.Models;


public class CVDocument
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FileName { get; set; } = string.Empty;
    public byte[] FileContent { get; set; } = Array.Empty<byte>();
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public bool IsValidCV { get; set; }
    public string RawText { get; set; } = string.Empty;
    public ParsedCV? ParsedData { get; set; }
}

