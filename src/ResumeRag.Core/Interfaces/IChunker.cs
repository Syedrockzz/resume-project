using ResumeRag.Core.Models;

namespace ResumeRag.Core.Interfaces;

public interface IChunker
{
    IReadOnlyList<ResumeChunk> Chunk(Guid resumeId, string rawText);
}
