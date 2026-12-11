using ResumeRag.Core.Models;

namespace ResumeRag.Core.Interfaces;

public interface IJobMatcher
{
    Task<JobMatchResponse> MatchAsync(
        Guid resumeId,
        int top = 5,
        string? location = null,
        string? experienceLevel = null,
        bool includeExplanations = true,
        CancellationToken ct = default);
}
