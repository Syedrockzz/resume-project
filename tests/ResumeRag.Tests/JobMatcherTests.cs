using ResumeRag.Core.Interfaces;
using ResumeRag.Core.Models;
using ResumeRag.Infrastructure.Matching;
using Xunit;

namespace ResumeRag.Tests;

public sealed class JobMatcherTests
{
    [Fact]
    public void ComputeJobScore_HigherSimilarityYieldsHigherScore()
    {
        var strong = JobMatcherService.ComputeJobScore(new[]
        {
            ("skills", 0.90),
            ("experience", 0.85),
            ("projects", 0.80)
        });

        var weak = JobMatcherService.ComputeJobScore(new[]
        {
            ("skills", 0.40),
            ("experience", 0.35),
            ("education", 0.30)
        });

        Assert.True(strong > weak);
        Assert.InRange(strong, 0.0, 1.0);
    }

    [Fact]
    public async Task MatchAsync_RanksJobsAndAssignsEvidenceCitations()
    {
        var resumeId = Guid.NewGuid();
        var store = new InMemoryVectorStore(resumeId);
        var explainer = new StubExplanationService();
        var matcher = new JobMatcherService(store, explainer);

        var response = await matcher.MatchAsync(resumeId, top: 2);

        Assert.Equal(resumeId, response.ResumeId);
        Assert.Equal(2, response.Matches.Count);
        Assert.Equal("J002", response.Matches[0].JobId);
        Assert.NotEmpty(response.Matches[0].Evidence);
        Assert.Equal(1, response.Matches[0].Evidence[0].Citation);
    }

    private sealed class StubExplanationService : IExplanationService
    {
        public Task<JobExplanation> ExplainAsync(Job job, IReadOnlyList<MatchEvidence> evidence, CancellationToken ct = default)
        {
            return Task.FromResult(new JobExplanation
            {
                WhyItFits = $"Matches {job.Title} [1].",
                MatchingEvidence = new[] { "C# [1]" },
                Gaps = Array.Empty<string>()
            });
        }
    }

    private sealed class InMemoryVectorStore : IVectorStore
    {
        private readonly Guid _resumeId;

        public InMemoryVectorStore(Guid resumeId) => _resumeId = resumeId;

        public Task InitializeAsync(CancellationToken ct = default) => Task.CompletedTask;
        public Task UpsertJobsAsync(IEnumerable<Job> jobs, CancellationToken ct = default) => Task.CompletedTask;
        public Task<int> GetJobCountAsync(CancellationToken ct = default) => Task.FromResult(2);
        public Task<IReadOnlyList<Job>> GetAllJobsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Job>>(Array.Empty<Job>());
        public Task SaveResumeAsync(Resume resume, IEnumerable<ResumeChunk> chunks, CancellationToken ct = default) => Task.CompletedTask;

        public Task<Resume?> GetResumeAsync(Guid resumeId, CancellationToken ct = default) =>
            Task.FromResult<Resume?>(resumeId == _resumeId ? new Resume { ResumeId = _resumeId, FileName = "test.pdf" } : null);

        public Task<IReadOnlyList<ResumeChunk>> GetResumeChunksAsync(Guid resumeId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<ResumeChunk>>(new[]
            {
                new ResumeChunk
                {
                    ChunkId = Guid.NewGuid(),
                    ResumeId = _resumeId,
                    Section = "skills",
                    ChunkIndex = 0,
                    Content = "C#, .NET, React, TypeScript",
                    Embedding = new[] { 1f, 0f }
                }
            });

        public Task<bool> UpdateChunkSectionAsync(Guid resumeId, Guid chunkId, string section, CancellationToken ct = default) => Task.FromResult(true);
        public Task AddChunksAsync(Guid resumeId, IEnumerable<ResumeChunk> chunks, CancellationToken ct = default) => Task.CompletedTask;
        public Task<bool> DeleteResumeAsync(Guid resumeId, CancellationToken ct = default) => Task.FromResult(true);

        public Task<IReadOnlyList<(Job Job, double Similarity)>> FindNearestJobsAsync(
            float[] queryEmbedding, int limit, string? location = null, string? experienceLevel = null, CancellationToken ct = default)
        {
            var list = new List<(Job, double)>
            {
                (new Job { JobId = "J002", Title = "Full Stack Developer (React + .NET)", Company = "Greenfield Apps", Location = "Pune", Skills = "React; .NET", Description = "Build web apps", ExperienceLevel = "Fresher" }, 0.91),
                (new Job { JobId = "J006", Title = "Data Analyst", Company = "Mango Commerce", Location = "Hyderabad", Skills = "SQL; Excel", Description = "Dashboards", ExperienceLevel = "Fresher" }, 0.42)
            };
            return Task.FromResult<IReadOnlyList<(Job, double)>>(list);
        }

        public Task<IReadOnlyList<MatchEvidence>> FindRelevantChunksAsync(Guid resumeId, float[] queryEmbedding, int limit, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<MatchEvidence>>(Array.Empty<MatchEvidence>());
    }
}
