using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace CVParser.Presentation.Services;

public interface IPdfReaderService
{
    Task<string> ExtractTextFromPdfAsync(byte[] pdfContent);
}

public class PdfReaderService : IPdfReaderService
{
    public async Task<string> ExtractTextFromPdfAsync(byte[] pdfContent)
    {
        if (pdfContent == null || pdfContent.Length == 0)
            return string.Empty;

        return await Task.Run(() =>
        {
            try
            {
                using var document = PdfDocument.Open(pdfContent);
                var sb = new StringBuilder();

                foreach (var page in document.GetPages())
                {
                    // 1. Use ContentOrderTextExtractor. 
                    // This is much better than page.Text for multi-column CVs.
                    // It attempts to follow the internal flow of the PDF content.
                    var text = ContentOrderTextExtractor.GetText(page);
                    
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        sb.AppendLine(text);
                    }
                    else
                    {
                        // Fallback: If ContentOrder fails, try word-based extraction
                        // This ensures spaces are preserved between words which 
                        // sometimes get merged in basic extraction.
                        var words = page.GetWords();
                        if (words != null)
                        {
                            sb.AppendLine(string.Join(" ", words.Select(w => w.Text)));
                        }
                    }
                }

                return CleanExtractedText(sb.ToString());
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to extract text from PDF. The file might be corrupted or password protected.", ex);
            }
        });
    }

    /// <summary>
    /// Cleans up common PDF extraction artifacts that confuse LLMs
    /// </summary>
    private string CleanExtractedText(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;

        // Remove NULL characters and other non-printable control characters
        var step1 = new string(input.Where(c => !char.IsControl(c) || c == '\n' || c == '\r' || c == '\t').ToArray());

        // Replace multiple spaces with a single space
        var step2 = System.Text.RegularExpressions.Regex.Replace(step1, @"[ ]{2,}", " ");

        // Trim each line
        var lines = step2.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None)
                         .Select(l => l.Trim())
                         .Where(l => !string.IsNullOrWhiteSpace(l));

        return string.Join(Environment.NewLine, lines);
    }
}