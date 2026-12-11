namespace ResumeRag.Core.Models;

public sealed class TailorResumeRequest
{
    public Guid ResumeId { get; init; }
    public required string JobDescription { get; init; }
    public string? TargetTitle { get; init; }
    public string TemplateId { get; init; } = "classic-ats";
}

public sealed class ResumeHeader
{
    public string Name { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? City { get; init; }
    public string? LinkedIn { get; init; }
    public string? GitHubOrPortfolio { get; init; }
}

public sealed class ResumeExperienceEntry
{
    public string Title { get; init; } = string.Empty;
    public string Organization { get; init; } = string.Empty;
    public string? Dates { get; init; }
    public IReadOnlyList<string> Details { get; init; } = Array.Empty<string>();
}

public sealed class ResumeEducationEntry
{
    public string Degree { get; init; } = string.Empty;
    public string Institution { get; init; } = string.Empty;
    public string? Dates { get; init; }
}

public sealed class ResumeDocument
{
    public ResumeHeader Header { get; init; } = new();
    public string Summary { get; init; } = string.Empty;
    public IReadOnlyList<string> Skills { get; init; } = Array.Empty<string>();
    public IReadOnlyList<ResumeExperienceEntry> Experience { get; init; } = Array.Empty<ResumeExperienceEntry>();
    public IReadOnlyList<ResumeExperienceEntry> Projects { get; init; } = Array.Empty<ResumeExperienceEntry>();
    public IReadOnlyList<ResumeEducationEntry> Education { get; init; } = Array.Empty<ResumeEducationEntry>();
    public string TemplateId { get; init; } = "classic-ats";
}

public sealed class TailoredBullet
{
    public required string Text { get; init; }
    public IReadOnlyList<int> Citations { get; init; } = Array.Empty<int>();
}

public sealed class TailoredSection
{
    public required string Title { get; init; }
    public IReadOnlyList<TailoredBullet> Bullets { get; init; } = Array.Empty<TailoredBullet>();
}

public sealed class TailoredResumeResponse
{
    public Guid ResumeId { get; init; }
    public required string TargetTitle { get; init; }
    public required string Summary { get; init; }
    public IReadOnlyList<TailoredSection> Sections { get; init; } = Array.Empty<TailoredSection>();
    public IReadOnlyList<MatchEvidence> Sources { get; init; } = Array.Empty<MatchEvidence>();
    public ResumeDocument Document { get; init; } = new();
}
