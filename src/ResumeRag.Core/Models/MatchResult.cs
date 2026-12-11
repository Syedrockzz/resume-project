namespace ResumeRag.Core.Models;

public sealed class MatchEvidence
{
    public int Citation { get; set; }
    public Guid ChunkId { get; init; }
    public required string Section { get; init; }
    public required string Text { get; init; }
    public double Similarity { get; init; }
}

public sealed class JobExplanation
{
    public required string WhyItFits { get; init; }
    public IReadOnlyList<string> MatchingEvidence { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Gaps { get; init; } = Array.Empty<string>();
}

public sealed class ScoredJobCandidate
{
    public required Job Job { get; init; }
    public double Score { get; init; }
    public IReadOnlyList<MatchEvidence> Evidence { get; init; } = Array.Empty<MatchEvidence>();
}

public sealed class JobMatch
{
    public required string JobId { get; init; }
    public required string Title { get; init; }
    public required string Company { get; init; }
    public required string Location { get; init; }
    public required string Skills { get; init; }
    public required string Description { get; init; }
    public required string ExperienceLevel { get; init; }
    public double Score { get; init; }
    public required string Explanation { get; init; }
    public IReadOnlyList<string> MatchingEvidence { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Gaps { get; init; } = Array.Empty<string>();
    public IReadOnlyList<MatchEvidence> Evidence { get; init; } = Array.Empty<MatchEvidence>();
}

public sealed class JobMatchResponse
{
    public Guid ResumeId { get; init; }
    public IReadOnlyList<JobMatch> Matches { get; init; } = Array.Empty<JobMatch>();
}
