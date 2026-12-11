namespace ResumeRag.Core.Models;

public sealed class Resume
{
    public Guid ResumeId { get; init; }
    public required string FileName { get; init; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}

public sealed class ResumeChunk
{
    public Guid ChunkId { get; init; }
    public Guid ResumeId { get; init; }
    public required string Section { get; set; }
    public int ChunkIndex { get; init; }
    public required string Content { get; init; }
    public float[]? Embedding { get; set; }
}

public sealed class ProjectSubmission
{
    public required string Name { get; init; }
    public string TechStack { get; init; } = string.Empty;
    public required string Description { get; init; }
    public string? ReadmeText { get; init; }
}

public sealed class BuildResumeProject
{
    public string Name { get; init; } = string.Empty;
    public string ToolsUsed { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
}

public sealed class BuildResumeRequest
{
    public required string FullName { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? City { get; init; }
    public string? LinkedIn { get; init; }
    public string? GitHubOrPortfolio { get; init; }
    public required string TargetRole { get; init; }
    public string ExperienceLevel { get; init; } = "Student or fresher";
    public string? CurrentOrLatestJob { get; init; }
    public required string DegreeAndField { get; init; }
    public string? College { get; init; }
    public string? GraduationYear { get; init; }
    public required string Skills { get; init; }
    public IReadOnlyList<BuildResumeProject> Projects { get; init; } = Array.Empty<BuildResumeProject>();
}
