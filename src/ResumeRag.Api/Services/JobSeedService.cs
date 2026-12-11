using ResumeRag.Core.Interfaces;
using ResumeRag.Infrastructure.Data;

namespace ResumeRag.Api.Services;

public sealed class JobSeedService : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _env;
    private readonly JobCsvLoader _csvLoader;
    private readonly IEmbeddingService _embeddingService;
    private readonly IVectorStore _vectorStore;
    private readonly ILogger<JobSeedService> _logger;
    private readonly SemaphoreSlim _seedLock = new(1, 1);

    public JobSeedService(
        IConfiguration configuration,
        IWebHostEnvironment env,
        JobCsvLoader csvLoader,
        IEmbeddingService embeddingService,
        IVectorStore vectorStore,
        ILogger<JobSeedService> logger)
    {
        _configuration = configuration;
        _env = env;
        _csvLoader = csvLoader;
        _embeddingService = embeddingService;
        _vectorStore = vectorStore;
        _logger = logger;
    }

    public string? ResolveJobsCsvPath()
    {
        var configuredPath = _configuration["Data:JobsCsvPath"] ?? "data/jobs.csv";
        var candidates = new[]
        {
            Path.GetFullPath(configuredPath),
            Path.GetFullPath(Path.Combine(_env.ContentRootPath, configuredPath)),
            Path.GetFullPath(Path.Combine(_env.ContentRootPath, "..", "..", configuredPath)),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, configuredPath))
        };

        return candidates.FirstOrDefault(File.Exists);
    }

    public async Task<int> EnsureSeededAsync(bool forceReimport = false, CancellationToken ct = default)
    {
        await _seedLock.WaitAsync(ct);
        try
        {
            await _vectorStore.InitializeAsync(ct);

            if (!forceReimport)
            {
                var existingCount = await _vectorStore.GetJobCountAsync(ct);
                if (existingCount > 0)
                {
                    return existingCount;
                }
            }

            var csvPath = ResolveJobsCsvPath()
                ?? throw new FileNotFoundException("Could not locate sample jobs dataset (data/jobs.csv).");

            var jobs = _csvLoader.LoadFromFile(csvPath);
            _logger.LogInformation("Seeding {Count} sample jobs from {CsvPath}...", jobs.Count, csvPath);

            foreach (var job in jobs)
            {
                job.Embedding = await _embeddingService.EmbedAsync(job.ToEmbeddingText(), ct);
            }

            await _vectorStore.UpsertJobsAsync(jobs, ct);
            _logger.LogInformation("Successfully seeded {Count} sample jobs into pgvector.", jobs.Count);
            return jobs.Count;
        }
        finally
        {
            _seedLock.Release();
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Auto-seed sample jobs in the background on startup; retry briefly if Postgres/Ollama are still starting.
        for (var attempt = 1; attempt <= 5 && !stoppingToken.IsCancellationRequested; attempt++)
        {
            try
            {
                await EnsureSeededAsync(forceReimport: false, stoppingToken);
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Automatic jobs.csv seeding attempt {Attempt}/5 did not complete. Will retry.",
                    attempt);
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }
    }
}
