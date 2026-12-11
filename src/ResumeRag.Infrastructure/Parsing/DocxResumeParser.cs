using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using ResumeRag.Core.Interfaces;

namespace ResumeRag.Infrastructure.Parsing;

public sealed class DocxResumeParser : IResumeParser
{
    public bool CanParse(string fileName) =>
        Path.GetExtension(fileName).Equals(".docx", StringComparison.OrdinalIgnoreCase);

    public Task<string> ExtractTextAsync(Stream stream, string fileName, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        memory.Position = 0;

        using var wordDoc = WordprocessingDocument.Open(memory, false);
        var body = wordDoc.MainDocumentPart?.Document?.Body;
        if (body is null)
        {
            return Task.FromResult(string.Empty);
        }

        var sb = new StringBuilder();
        foreach (var element in body.Elements())
        {
            ct.ThrowIfCancellationRequested();

            if (element is Paragraph p)
            {
                var line = p.InnerText.Trim();
                if (!string.IsNullOrWhiteSpace(line))
                {
                    sb.AppendLine(line);
                }
            }
            else if (element is Table table)
            {
                foreach (var row in table.Elements<TableRow>())
                {
                    var cells = row.Elements<TableCell>()
                        .Select(c => c.InnerText.Trim())
                        .Where(t => !string.IsNullOrWhiteSpace(t));
                    var rowText = string.Join(" | ", cells);
                    if (!string.IsNullOrWhiteSpace(rowText))
                    {
                        sb.AppendLine(rowText);
                    }
                }
            }
        }

        return Task.FromResult(sb.ToString().Trim());
    }
}
