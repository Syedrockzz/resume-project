using ResumeRag.Core.Interfaces;
using ResumeRag.Core.Models;

namespace ResumeRag.Infrastructure.Matching;

public sealed class JobMatcherService : IJobMatcher
{
    private const int CandidatePoolLimit = 60;
    private const int MaxEvidencePerJob = 3;

    private static readonly Dictionary<string, double> SectionWeights = new(StringComparer.OrdinalIgnoreCase)
    {
        ["skills"] = 1.25,
        ["experience"] = 1.15,
        ["projects"] = 1.10,
        ["summary"] = 0.95,
        ["certifications"] = 0.90,
        ["education"] = 0.85,
        ["general"] = 1.00
    };

    private readonly IVectorStore _vectorStore;
    private readonly IExplanationService _explanationService;

    public JobMatcherService(IVectorStore vectorStore, IExplanationService explanationService)
    {
        _vectorStore = vectorStore;
        _explanationService = explanationService;
    }

    public async Task<JobMatchResponse> MatchAsync(
        Guid resumeId,
        int top = 5,
        string? location = null,
        string? experienceLevel = null,
        bool includeExplanations = true,
        CancellationToken ct = default)
    {
        var clampedTop = Math.Clamp(top, 1, 10);

        var resume = await _vectorStore.GetResumeAsync(resumeId, ct);
        if (resume is null)
        {
            throw new KeyNotFoundException($"Resume '{resumeId}' was not found.");
        }

        var chunks = await _vectorStore.GetResumeChunksAsync(resumeId, ct);
        if (chunks.Count == 0)
        {
            return new JobMatchResponse { ResumeId = resumeId, Matches = Array.Empty<JobMatch>() };
        }

        // Accumulate chunk-to-job cosine similarities per job.
        var jobBuckets = new Dictionary<string, JobMatchBucket>(StringComparer.OrdinalIgnoreCase);

        foreach (var chunk in chunks)
        {
            if (chunk.Embedding is null || chunk.Embedding.Length == 0)
            {
                continue;
            }

            var nearest = await _vectorStore.FindNearestJobsAsync(
                chunk.Embedding,
                CandidatePoolLimit,
                location,
                experienceLevel,
                ct);

            foreach (var (job, similarity) in nearest)
            {
                if (!jobBuckets.TryGetValue(job.JobId, out var bucket))
                {
                    bucket = new JobMatchBucket(job);
                    jobBuckets[job.JobId] = bucket;
                }

                bucket.ChunkMatches.Add((chunk, similarity));
            }
        }

        var ranked = jobBuckets.Values
            .Select(bucket =>
            {
                var orderedEvidence = bucket.ChunkMatches
                    .OrderByDescending(m => m.Similarity)
                    .GroupBy(m => m.Chunk.ChunkId)
                    .Select(g => g.First())
                    .Take(MaxEvidencePerJob)
                    .Select((m, idx) => new MatchEvidence
                    {
                        Citation = idx + 1,
                        ChunkId = m.Chunk.ChunkId,
                        Section = m.Chunk.Section,
                        Text = m.Chunk.Content,
                        Similarity = Math.Round(m.Similarity, 4)
                    })
                    .ToList();

                var score = ComputeJobScore(
                    bucket.ChunkMatches.Select(m => (m.Chunk.Section, m.Similarity)).ToList());

                return new ScoredJobCandidate
                {
                    Job = bucket.Job,
                    Score = Math.Round(score, 4),
                    Evidence = orderedEvidence
                };
            })
            .OrderByDescending(c => c.Score)
            .Take(clampedTop)
            .ToList();

        var matches = new List<JobMatch>(ranked.Count);
        foreach (var candidate in ranked)
        {
            var explanation = includeExplanations
                ? await _explanationService.ExplainAsync(candidate.Job, candidate.Evidence, ct)
                : new JobExplanation
                {
                    WhyItFits = string.Empty,
                    MatchingEvidence = Array.Empty<string>(),
                    Gaps = Array.Empty<string>()
                };

            matches.Add(new JobMatch
            {
                JobId = candidate.Job.JobId,
                Title = candidate.Job.Title,
                Company = candidate.Job.Company,
                Location = candidate.Job.Location,
                Skills = candidate.Job.Skills,
                Description = candidate.Job.Description,
                ExperienceLevel = candidate.Job.ExperienceLevel,
                Score = candidate.Score,
                Explanation = explanation.WhyItFits,
                MatchingEvidence = explanation.MatchingEvidence,
                Gaps = explanation.Gaps,
                Evidence = candidate.Evidence
            });
        }

        return new JobMatchResponse
        {
            ResumeId = resumeId,
            Matches = matches
        };
    }

    /// <summary>
    /// Combines the top-3 chunk similarity average with the weighted best-chunk-per-section score.
    /// </summary>
    public static double ComputeJobScore(IReadOnlyList<(string Section, double Similarity)> chunkSimilarities)
    {
        if (chunkSimilarities.Count == 0)
        {
            return 0.0;
        }

        var top3Avg = chunkSimilarities
            .Select(x => x.Similarity)
            .OrderByDescending(x => x)
            .Take(3)
            .Average();

        var bestBySection = chunkSimilarities
            .GroupBy(x => x.Section, StringComparer.OrdinalIgnoreCase)
            .Select(g => new
            {
                Section = g.Key,
                Best = g.Max(x => x.Similarity),
                Weight = SectionWeights.TryGetValue(g.Key, out var w) ? w : 1.0
            })
            .ToList();

        var weightedSum = bestBySection.Sum(x => x.Best * x.Weight);
        var totalWeight = bestBySection.Sum(x => x.Weight);
        var weightedAvg = totalWeight > 0 ? weightedSum / totalWeight : top3Avg;

        var blended = (0.55 * top3Avg) + (0.45 * weightedAvg);
        return Math.Clamp(blended, 0.0, 1.0);
    }

    private sealed class JobMatchBucket(Job job)
    {
        public Job Job { get; } = job;
        public List<(ResumeChunk Chunk, double Similarity)> ChunkMatches { get; } = new();
    }
}
