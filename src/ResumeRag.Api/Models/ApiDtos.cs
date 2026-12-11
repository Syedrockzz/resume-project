namespace ResumeRag.Api.Models;

public sealed record ImportJobsResponse(int ImportedCount, string SourcePath);

public sealed record ResumeChunkDto(
    Guid ChunkId,
    Guid ResumeId,
    string Section,
    int ChunkIndex,
    string Content);

public sealed record UploadResumeResponse(
    Guid ResumeId,
    string FileName,
    int ChunkCount,
    IReadOnlyList<ResumeChunkDto> Chunks);

public sealed record UpdateChunkSectionRequest(string Section);

public sealed record HealthResponse(
    string Status,
    bool DatabaseReady,
    int JobCount,
    string EmbeddingModel,
    string ChatModel,
    string? DatabaseError = null);
