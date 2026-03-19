using System.ClientModel;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using CVParser.Presentation.Models;
using Microsoft.EntityFrameworkCore;
using OpenAI;
using OpenAI.Chat;

namespace CVParser.Presentation.Services;


public interface ICVParserService
{
    Task<ParsedCV> ParseCVAsync(CVDocument document);
    Task<bool> IsCVAsync(string text);
    Task LearnFromCVAsync(ParsedCV parsedCV);
}



public class CVParserService : ICVParserService
{
    private readonly IPdfReaderService _pdfReader;
    private readonly CVParsingContext _context;
    private readonly IConfiguration _configuration;

    public CVParserService(
        IPdfReaderService pdfReader, 
        CVParsingContext context,
        IConfiguration configuration)
    {
        _pdfReader = pdfReader;
        _context = context;
        _configuration = configuration;
    }

public async Task<bool> IsCVAsync(string text)
{
    try
    {
        var apiKey = _configuration["Gemini:ApiKey"];
        // Ensure you use a modern model like gemini-1.5-flash or 2.0-flash
        var model = _configuration["Gemini:Model"] ?? "gemini-1.5-flash"; 
        var restUrl = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";

        // 1. Tell the prompt exactly what JSON structure to return
        var promptText = $@"
You are an HR Assistant. Analyze the provided text and determine if it is a CV, Resume, or Professional Profile.

Criteria for 'true':
- Contains a person's name and contact information.
- Contains sections like Experience, Education, Skills, or Projects.
- Even if it looks like a template or has some formatting issues from PDF extraction, if it describes a person's professional background, it is a CV.

Criteria for 'false':
- It is a job description (looking for a candidate).
- It is a random article, a blank form, or unrelated text.

Reply ONLY with 'true' or 'false'.

TEXT TO ANALYZE:
{text.Substring(0, Math.Min(4000, text.Length))}";

        var requestBody = new
        {
            contents = new[]
            {
                new { parts = new[] { new { text = promptText } } }
            },
            generationConfig = new
            {
                // 2. This field forces the model to output valid JSON
                response_mime_type = "application/json",
                temperature = 0.1
            }
        };

        using var http = new HttpClient();
        var content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

        var response = await http.PostAsync(restUrl, content);
        response.EnsureSuccessStatusCode();

        var respJson = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(respJson);

        var jsonResponseString = doc.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString() ?? "false";

// Remove surrounding quotes if present
        jsonResponseString = jsonResponseString.Trim().Trim('"').Trim();

// Convert to boolean
        var isCV = jsonResponseString.Equals("true", StringComparison.OrdinalIgnoreCase);

        return isCV;
    }
    catch (Exception ex)
    {
        // Default to false or rethrow depending on your needs
        return false; 
    }
}

    public async Task<ParsedCV> ParseCVAsync(CVDocument document)
{
    try
    {
        var text = await _pdfReader.ExtractTextFromPdfAsync(document.FileContent);

        // 1. Precise prompt for JSON Mode
        var prompt = $@"
You are a highly skilled HR Data Extraction AI. Your task is to parse a CV text into a clean, structured JSON format with high accuracy. Be meticulous in reading the content, cleaning formatting, and extracting only meaningful information.

### Extraction Guidelines:

1. **Text Cleaning**:
   - Remove extra line breaks, excessive whitespace, and page artifacts from PDFs.
   - Merge broken sentences and bullet points into coherent, readable text.
   - Correct obvious formatting issues while keeping the original meaning.

2. **Field Accuracy**:
   - Ignore placeholders like 'EMAIL ADDRESS', 'LINKEDIN URL', or 'TWITTER HANDLE' if no real value exists.
   - Extract emails, phone numbers, and URLs wherever present.
   - Detect full names, professional titles, and addresses intelligently.

3. **Structured Arrays**:
   - **Education**: Extract [institution, degree, startDate, endDate]. Include missing dates as empty strings.
   - **Work Experience**: Extract [company, role, startDate, endDate, description]. Descriptions should be arrays of bullet points, each a meaningful responsibility or achievement.
   - **Projects**: Extract [name, description]. Merge fragmented descriptions into full sentences.
   - **Skills**: Flatten all skills into a single array of strings. Remove duplicates and generic terms like 'skills' or 'competencies'.
   - **Languages & Certifications**: Detect from the text if mentioned; otherwise leave empty.

4. **Links & Online Presence**:
   - Detect LinkedIn, GitHub, portfolio, Twitter, personal website, and any other meaningful URLs.
   - Ignore generic placeholders or empty labels.

5. **Dynamic Categories**:
   - Identify AI-detectable categories like 'Leadership', 'Teamwork', 'Technical Skills', 'Achievements', etc., and group relevant items from work, education, or projects under them.
   - Use a dictionary format: 
### Dynamic Categories Example:
{{ ""CategoryName"": [""Item1"", ""Item2""] }}

6. **JSON Output Rules**:
   - Return **only valid JSON** with no extra markdown, text explanation, or formatting.
   - Use empty strings or empty arrays for missing fields.
   - Maintain consistent key names exactly as shown in the target structure.

### Target JSON Structure:
{{
  ""personal"": {{
    ""fullName"": """",
    ""email"": """",
    ""phone"": """",
    ""address"": """",
    ""summary"": """",
    ""title"": """"
  }},
  ""education"": [],
  ""workExperience"": [],
  ""skills"": [],
  ""languages"": [],
  ""certifications"": [],
  ""projects"": [],
  ""links"": {{
    ""linkedIn"": """",
    ""gitHub"": """",
    ""portfolio"": """",
    ""twitter"": """",
    ""website"": """",
    ""otherLinks"": []
  }},
  ""dynamicCategories"": {{}}
}}

### CV TEXT:
{text}";

        var apiKey = _configuration["Gemini:ApiKey"];
        // Note: Use gemini-1.5-flash or gemini-2.0-flash-exp. 
        // 'gemini-2.5-flash' does not exist yet.
        var model = _configuration["Gemini:Model"] ?? "gemini-1.5-flash";
        var restUrl = $"https://generativelanguage.googleapis.com/v1/models/{model}:generateContent?key={apiKey}";

        // 2. Correct Gemini Request Structure with JSON Mode
        var requestBody = new
        {
            contents = new[]
            {
                new { parts = new[] { new { text = prompt } } }
            },
            generationConfig = new
            {
                temperature = 0.1,
                maxOutputTokens = 8192
                // CVs can be long
            }
        };

        using var http = new HttpClient();
        var content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

        var response = await http.PostAsync(restUrl, content);
        
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync();
            throw new Exception($"Gemini API Error: {response.StatusCode} - {errorBody}");
        }

        var respJson = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(respJson);

        // 3. Correct Response Parsing Path
        var jsonResponseString = doc.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString() ?? "{}";

        jsonResponseString = jsonResponseString.Trim();
        if (jsonResponseString.StartsWith("```json"))
            jsonResponseString = jsonResponseString.Substring(7);
        else if (jsonResponseString.StartsWith("```"))
            jsonResponseString = jsonResponseString.Substring(3);

        if (jsonResponseString.EndsWith("```"))
            jsonResponseString = jsonResponseString.Substring(0, jsonResponseString.Length - 3);

        jsonResponseString = jsonResponseString.Trim();

// Deserialize into ParsedCV
        var parsedCV = JsonSerializer.Deserialize<ParsedCV>(jsonResponseString, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (parsedCV != null)
        {
            parsedCV.CVDocumentId = document.Id;
            parsedCV.ParsedAt = DateTime.UtcNow;
            parsedCV.ConfidenceScore = 0.85;

            // Extract additional links as backup
            ExtractLinksFromText(document.RawText, parsedCV.Links);
        }

        document.ParsedData = parsedCV;
        document.IsValidCV = parsedCV != null;
        
        ExtractLinksFromText(text, parsedCV.Links);

        return parsedCV;
    }
    catch (Exception ex)
    {
        throw new InvalidOperationException($"Failed to parse CV via Gemini: {ex.Message}", ex);
    }
}

    public async Task LearnFromCVAsync(ParsedCV parsedCV)
    {
        foreach (var category in parsedCV.DynamicCategories.Keys)
        {
            var existingCategory = await _context.CVCategories
                .FirstOrDefaultAsync(c => c.Name.ToLower() == category.ToLower());

            if (existingCategory == null)
            {
                var newCategory = new CVCategory
                {
                    Name = category,
                    Description = $"Learned from CV parsing on {DateTime.UtcNow:yyyy-MM-dd}",
                    IsSystemDefined = false,
                    UsageCount = 1,
                    Keywords = ExtractKeywords(parsedCV.DynamicCategories[category])
                };
                
                await _context.CVCategories.AddAsync(newCategory);
            }
            else
            {
                existingCategory.UsageCount++;
                var newKeywords = ExtractKeywords(parsedCV.DynamicCategories[category]);
                foreach (var keyword in newKeywords)
                    if (!existingCategory.Keywords.Contains(keyword))
                        existingCategory.Keywords.Add(keyword);

                _context.CVCategories.Update(existingCategory);
            }
        }

        await _context.SaveChangesAsync();
    }

    private void ExtractLinksFromText(string text, ContactLinks links)
    {
        var githubMatches = Regex.Matches(text, @"github\.com/([\w-]+(?:/[\w-]+)?)", RegexOptions.IgnoreCase);
        foreach (Match match in githubMatches)
        {
            var url = "https://" + match.Value;
            if (string.IsNullOrEmpty(links.GitHub)) links.GitHub = url;
            else if (!links.OtherLinks.Contains(url)) links.OtherLinks.Add(url);
        }

        var linkedinMatch = Regex.Match(text, @"linkedin\.com/in/([\w-]+)", RegexOptions.IgnoreCase);
        if (linkedinMatch.Success && string.IsNullOrEmpty(links.LinkedIn))
            links.LinkedIn = "https://" + linkedinMatch.Value;

        var urlMatches = Regex.Matches(text, @"https?://[\w\-\.]+\.[a-z]{2,}(?:/[\w\-\.~:/?#\[\]@!$&'()*+,;=]*)?", RegexOptions.IgnoreCase);
        foreach (Match match in urlMatches)
        {
            var url = match.Value;
            var lowerUrl = url.ToLower();
            if (lowerUrl.Contains("github") && string.IsNullOrEmpty(links.GitHub)) links.GitHub = url;
            else if (lowerUrl.Contains("linkedin") && string.IsNullOrEmpty(links.LinkedIn)) links.LinkedIn = url;
            else if ((lowerUrl.Contains("twitter") || lowerUrl.Contains("x.com")) && string.IsNullOrEmpty(links.Twitter)) links.Twitter = url;
            else if (!links.OtherLinks.Contains(url)) links.OtherLinks.Add(url);
        }
    }

    private List<string> ExtractKeywords(List<string> content)
    {
        var stopWords = new HashSet<string> { "the", "and", "for", "with", "this", "that", "from", "have", "are", "was" };
        return content
            .SelectMany(c => c.Split(new[] { ' ', ',', '.', '!', '?' }, StringSplitOptions.RemoveEmptyEntries))
            .Where(w => w.Length > 3 && !stopWords.Contains(w.ToLower()))
            .GroupBy(w => w.ToLower())
            .OrderByDescending(g => g.Count())
            .Take(10)
            .Select(g => g.Key)
            .ToList();
    }
}