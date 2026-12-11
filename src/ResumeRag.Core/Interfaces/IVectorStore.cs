using ResumeRag.Core.Models;

namespace ResumeRag.Core.Interfaces;

public sealed record JobChunkSimilarity(Job Job, ResumeChunk Chunk, double Similarity);

public interface IVectorStore
{
    Task InitializeAsync(CancellationToken ct = default);
    Task UpsertJobsAsync(IEnumerable<Job> jobs, CancellationToken ct = default);
    Task<int> GetJobCountAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Job>> GetAllJobsAsync(CancellationToken ct = default);

    Task SaveResumeAsync(Resume resume, IEnumerable<ResumeChunk> chunks, CancellationToken ct = default);
    Task<Resume?> GetResumeAsync(Guid resumeId, CancellationToken ct = default);
    Task<IReadOnlyList<ResumeChunk>> GetResumeChunksAsync(Guid resumeId, CancellationToken ct = default);
    Task<bool> UpdateChunkSectionAsync(Guid resumeId, Guid chunkId, string section, CancellationToken ct = default);
    Task AddChunksAsync(Guid resumeId, IEnumerable<ResumeChunk> chunks, CancellationToken ct = default);
    Task<bool> DeleteResumeAsync(Guid resumeId, CancellationToken ct = default);

    Task<IReadOnlyList<(Job Job, double Similarity)>> FindNearestJobsAsync(
        float[] queryEmbedding,
        int limit,
        string? location = null,
        string? experienceLevel = null,
        CancellationToken ct = default);

    Task<IReadOnlyList<MatchEvidence>> FindRelevantChunksAsync(
        Guid resumeId,
        float[] queryEmbedding,
        int limit,
        CancellationToken ct = default);
}
