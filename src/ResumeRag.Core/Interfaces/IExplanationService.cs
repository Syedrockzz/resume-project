using ResumeRag.Core.Models;

namespace ResumeRag.Core.Interfaces;

public interface IExplanationService
{
    Task<JobExplanation> ExplainAsync(
        Job job,
        IReadOnlyList<MatchEvidence> evidence,
        CancellationToken ct = default);
}
