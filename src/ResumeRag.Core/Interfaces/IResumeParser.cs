namespace ResumeRag.Core.Interfaces;

public interface IResumeParser
{
    bool CanParse(string fileName);
    Task<string> ExtractTextAsync(Stream stream, string fileName, CancellationToken ct = default);
}
