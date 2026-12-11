namespace ResumeRag.Core.Models;

public sealed class Job
{
    public required string JobId { get; init; }
    public required string Title { get; init; }
    public string Company { get; init; } = string.Empty;
    public string Location { get; init; } = string.Empty;
    public string Skills { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string ExperienceLevel { get; init; } = string.Empty;
    public float[]? Embedding { get; set; }

    /// <summary>
    /// Builds the text representation embedded into pgvector.
    /// Company and location are excluded from embeddings and used for display/filtering.
    /// </summary>
    public string ToEmbeddingText() => $"{Title}. Skills: {Skills}. {Description}";
}
