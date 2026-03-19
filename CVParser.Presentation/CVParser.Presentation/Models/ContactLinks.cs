namespace CVParser.Presentation.Models;

public class ContactLinks
{
    public int Id { get; set; }
    public string LinkedIn { get; set; } = string.Empty;
    public string GitHub { get; set; } = string.Empty;
    public string Portfolio { get; set; } = string.Empty;
    public string Twitter { get; set; } = string.Empty;
    public string Website { get; set; } = string.Empty;
    public List<string> OtherLinks { get; set; } = new();
}