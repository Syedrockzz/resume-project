using ResumeRag.Core.Interfaces;

namespace ResumeRag.Infrastructure.Parsing;

public sealed class CompositeResumeParser
{
    private readonly IReadOnlyList<IResumeParser> _parsers;

    public CompositeResumeParser(IEnumerable<IResumeParser> parsers)
    {
        _parsers = parsers.ToList();
    }

    public async Task<string> ExtractTextAsync(Stream stream, string fileName, CancellationToken ct = default)
    {
        var ext = Path.GetExtension(fileName);
        if (ext.Equals(".txt", StringComparison.OrdinalIgnoreCase) ||
            ext.Equals(".md", StringComparison.OrdinalIgnoreCase))
        {
            using var reader = new StreamReader(stream, leaveOpen: true);
            return await reader.ReadToEndAsync(ct);
        }

        var parser = _parsers.FirstOrDefault(p => p.CanParse(fileName))
            ?? throw new NotSupportedException($"Unsupported resume file format '{ext}'. Please upload a PDF or DOCX file.");

        return await parser.ExtractTextAsync(stream, fileName, ct);
    }
}
