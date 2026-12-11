using UglyToad.PdfPig;
using ResumeRag.Core.Interfaces;

namespace ResumeRag.Infrastructure.Parsing;

public sealed class PdfResumeParser : IResumeParser
{
    public bool CanParse(string fileName) =>
        Path.GetExtension(fileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase);

    public Task<string> ExtractTextAsync(Stream stream, string fileName, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        memory.Position = 0;

        using var document = PdfDocument.Open(memory);
        var pages = new List<string>();
        foreach (var page in document.GetPages())
        {
            ct.ThrowIfCancellationRequested();
            if (!string.IsNullOrWhiteSpace(page.Text))
            {
                pages.Add(page.Text.Trim());
            }
        }

        return Task.FromResult(string.Join(Environment.NewLine + Environment.NewLine, pages));
    }
}
