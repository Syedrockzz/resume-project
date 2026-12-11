using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ResumeRag.Api.Models;
using ResumeRag.Api.Services;
using ResumeRag.Core.Interfaces;
using ResumeRag.Core.Models;
using ResumeRag.Infrastructure.Chunking;
using ResumeRag.Infrastructure.Data;
using ResumeRag.Infrastructure.Embeddings;
using ResumeRag.Infrastructure.Export;
using ResumeRag.Infrastructure.Llm;
using ResumeRag.Infrastructure.Matching;
using ResumeRag.Infrastructure.Options;
using ResumeRag.Infrastructure.Parsing;
using ResumeRag.Infrastructure.Vector;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<OllamaOptions>(builder.Configuration.GetSection(OllamaOptions.SectionName));
builder.Services.Configure<DatabaseOptions>(builder.Configuration.GetSection(DatabaseOptions.SectionName));

var ollamaBaseUrl = builder.Configuration[$"{OllamaOptions.SectionName}:BaseUrl"] ?? "http://localhost:11434";

builder.Services.AddHttpClient<IEmbeddingService, OllamaEmbeddingService>(client =>
{
    client.BaseAddress = new Uri(ollamaBaseUrl);
    client.Timeout = TimeSpan.FromMinutes(2);
});

builder.Services.AddHttpClient<IExplanationService, OllamaExplanationService>(client =>
{
    client.BaseAddress = new Uri(ollamaBaseUrl);
    client.Timeout = TimeSpan.FromMinutes(3);
});

builder.Services.AddHttpClient<ITailorService, OllamaTailorService>(client =>
{
    client.BaseAddress = new Uri(ollamaBaseUrl);
    client.Timeout = TimeSpan.FromMinutes(3);
});

builder.Services.AddSingleton<IVectorStore, PgVectorStore>();
builder.Services.AddSingleton<IResumeParser, PdfResumeParser>();
builder.Services.AddSingleton<IResumeParser, DocxResumeParser>();
builder.Services.AddSingleton<CompositeResumeParser>();
builder.Services.AddSingleton<IChunker, SectionChunker>();
builder.Services.AddSingleton<JobCsvLoader>();
builder.Services.AddSingleton<JobSeedService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<JobSeedService>());
builder.Services.AddScoped<IJobMatcher, JobMatcherService>();
builder.Services.AddSingleton<IPdfExportService, QuestPdfExportService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendDev", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "ResumeRag API",
        Version = "v1",
        Description = "RAG pipeline for resume matching, grounded explanations, and tailored resume generation."
    });
});

var app = builder.Build();

app.UseCors("FrontendDev");

app.UseExceptionHandler(exceptionApp =>
{
    exceptionApp.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("GlobalException");
        if (exception is not null)
        {
            logger.LogError(exception, "Unhandled error processing {Method} {Path}", context.Request.Method, context.Request.Path);
        }

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new
        {
            error = exception?.Message ?? "An unexpected server error occurred."
        });
    });
});

app.UseSwagger();
app.UseSwaggerUI();

// Ensure pgvector extension and tables exist at startup when Postgres is reachable.
try
{
    using var scope = app.Services.CreateScope();
    var vectorStore = scope.ServiceProvider.GetRequiredService<IVectorStore>();
    await vectorStore.InitializeAsync();
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex, "Database initialization skipped at startup (Postgres may not be running yet).");
}

app.MapGet("/health", async (
    IVectorStore vectorStore,
    IOptions<OllamaOptions> ollamaOptions,
    CancellationToken ct) =>
{
    try
    {
        var count = await vectorStore.GetJobCountAsync(ct);
        return Results.Ok(new HealthResponse(
            "ok",
            true,
            count,
            ollamaOptions.Value.EmbeddingModel,
            ollamaOptions.Value.ChatModel));
    }
    catch (Exception ex)
    {
        return Results.Ok(new HealthResponse(
            "degraded",
            false,
            0,
            ollamaOptions.Value.EmbeddingModel,
            ollamaOptions.Value.ChatModel,
            ex.Message));
    }
})
.WithName("GetHealth")
.Produces<HealthResponse>(StatusCodes.Status200OK);

app.MapPost("/jobs/import", async (
    JobSeedService seedService,
    CancellationToken ct) =>
{
    var csvPath = seedService.ResolveJobsCsvPath();
    if (csvPath is null)
    {
        return Results.NotFound(new { error = "Could not locate sample jobs CSV (data/jobs.csv)." });
    }

    var count = await seedService.EnsureSeededAsync(forceReimport: true, ct);
    return Results.Ok(new ImportJobsResponse(count, csvPath));
})
.WithName("ImportJobs")
.Produces<ImportJobsResponse>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound);

app.MapGet("/jobs", async (IVectorStore vectorStore, CancellationToken ct) =>
{
    var jobs = await vectorStore.GetAllJobsAsync(ct);
    return Results.Ok(jobs);
})
.WithName("ListJobs")
.Produces<IReadOnlyList<Job>>(StatusCodes.Status200OK);

app.MapPost("/resume", async (
    IFormFile? file,
    CompositeResumeParser parser,
    IChunker chunker,
    IEmbeddingService embeddingService,
    IVectorStore vectorStore,
    CancellationToken ct) =>
{
    if (file is null || file.Length == 0)
    {
        return Results.BadRequest(new { error = "Please upload a non-empty PDF or DOCX resume file." });
    }

    string extractedText;
    try
    {
        await using var stream = file.OpenReadStream();
        extractedText = await parser.ExtractTextAsync(stream, file.FileName, ct);
    }
    catch (NotSupportedException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }

    if (string.IsNullOrWhiteSpace(extractedText))
    {
        return Results.BadRequest(new { error = "No readable text could be extracted from the uploaded file." });
    }

    var resumeId = Guid.NewGuid();
    var chunks = chunker.Chunk(resumeId, extractedText);
    if (chunks.Count == 0)
    {
        return Results.BadRequest(new { error = "Resume text could not be split into sections." });
    }

    var response = await SaveAndEmbedResumeAsync(
        resumeId,
        file.FileName,
        chunks,
        embeddingService,
        vectorStore,
        ct);

    return Results.Created($"/resume/{resumeId}/chunks", response);
})
.DisableAntiforgery()
.WithName("UploadResume")
.Produces<UploadResumeResponse>(StatusCodes.Status201Created)
.Produces(StatusCodes.Status400BadRequest);

app.MapPost("/resume/build", async (
    [FromBody] BuildResumeRequest request,
    IEmbeddingService embeddingService,
    IVectorStore vectorStore,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.FullName))
        return Results.BadRequest(new { error = "Add your name to continue." });
    if (string.IsNullOrWhiteSpace(request.TargetRole))
        return Results.BadRequest(new { error = "Add a target role to continue." });
    if (string.IsNullOrWhiteSpace(request.DegreeAndField))
        return Results.BadRequest(new { error = "Add your degree to continue." });

    var skillTokens = request.Skills
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    if (skillTokens.Length == 0)
        return Results.BadRequest(new { error = "Add at least one skill to continue." });

    var resumeId = Guid.NewGuid();
    var chunks = new List<ResumeChunk>();
    var index = 0;

    var summaryParts = new List<string>
    {
        $"{request.FullName.Trim()} — Target role: {request.TargetRole.Trim()}.",
        $"Experience level: {request.ExperienceLevel.Trim()}."
    };
    if (!string.IsNullOrWhiteSpace(request.City))
    {
        summaryParts.Add($"City: {request.City.Trim()}.");
    }
    if (!string.IsNullOrWhiteSpace(request.Email))
        summaryParts.Add($"Email: {request.Email.Trim()}.");
    if (!string.IsNullOrWhiteSpace(request.Phone))
        summaryParts.Add($"Phone: {request.Phone.Trim()}.");
    if (!string.IsNullOrWhiteSpace(request.LinkedIn))
        summaryParts.Add($"LinkedIn: {request.LinkedIn.Trim()}.");
    if (!string.IsNullOrWhiteSpace(request.GitHubOrPortfolio))
        summaryParts.Add($"GitHub or portfolio: {request.GitHubOrPortfolio.Trim()}.");
    chunks.Add(new ResumeChunk
    {
        ChunkId = Guid.NewGuid(),
        ResumeId = resumeId,
        Section = "summary",
        ChunkIndex = index++,
        Content = string.Join(' ', summaryParts)
    });

    chunks.Add(new ResumeChunk
    {
        ChunkId = Guid.NewGuid(),
        ResumeId = resumeId,
        Section = "skills",
        ChunkIndex = index++,
        Content = $"Skills: {string.Join(", ", skillTokens)}"
    });

    if (!string.IsNullOrWhiteSpace(request.CurrentOrLatestJob))
    {
        chunks.Add(new ResumeChunk
        {
            ChunkId = Guid.NewGuid(),
            ResumeId = resumeId,
            Section = "experience",
            ChunkIndex = index++,
            Content = $"Current or latest role: {request.CurrentOrLatestJob.Trim()}"
        });
    }

    var eduParts = new List<string> { request.DegreeAndField.Trim() };
    if (!string.IsNullOrWhiteSpace(request.College))
        eduParts.Add(request.College.Trim());
    if (!string.IsNullOrWhiteSpace(request.GraduationYear))
        eduParts.Add($"Class of {request.GraduationYear.Trim()}");

    chunks.Add(new ResumeChunk
    {
        ChunkId = Guid.NewGuid(),
        ResumeId = resumeId,
        Section = "education",
        ChunkIndex = index++,
        Content = $"Education: {string.Join(", ", eduParts)}"
    });

    foreach (var project in request.Projects)
    {
        if (string.IsNullOrWhiteSpace(project.Name) && string.IsNullOrWhiteSpace(project.Description))
            continue;

        var projParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(project.Name))
            projParts.Add($"Project: {project.Name.Trim()}.");
        if (!string.IsNullOrWhiteSpace(project.ToolsUsed))
            projParts.Add($"Tools used: {project.ToolsUsed.Trim()}.");
        if (!string.IsNullOrWhiteSpace(project.Description))
            projParts.Add(project.Description.Trim());

        chunks.Add(new ResumeChunk
        {
            ChunkId = Guid.NewGuid(),
            ResumeId = resumeId,
            Section = "projects",
            ChunkIndex = index++,
            Content = string.Join(' ', projParts)
        });
    }

    var displayName = $"{request.FullName.Trim()} (Resume Builder)";
    var response = await SaveAndEmbedResumeAsync(
        resumeId,
        displayName,
        chunks,
        embeddingService,
        vectorStore,
        ct);

    return Results.Created($"/resume/{resumeId}/chunks", response);
})
.WithName("BuildResume")
.Produces<UploadResumeResponse>(StatusCodes.Status201Created)
.Produces(StatusCodes.Status400BadRequest);

app.MapGet("/resume/{id:guid}/chunks", async (Guid id, IVectorStore vectorStore, CancellationToken ct) =>
{
    var resume = await vectorStore.GetResumeAsync(id, ct);
    if (resume is null)
    {
        return Results.NotFound(new { error = $"Resume '{id}' was not found." });
    }

    var chunks = await vectorStore.GetResumeChunksAsync(id, ct);
    var dtos = chunks
        .Select(c => new ResumeChunkDto(c.ChunkId, c.ResumeId, c.Section, c.ChunkIndex, c.Content))
        .ToList();

    return Results.Ok(dtos);
})
.WithName("GetResumeChunks")
.Produces<IReadOnlyList<ResumeChunkDto>>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound);

app.MapPatch("/resume/{id:guid}/chunks/{chunkId:guid}", async (
    Guid id,
    Guid chunkId,
    [FromBody] UpdateChunkSectionRequest body,
    IVectorStore vectorStore,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(body.Section))
    {
        return Results.BadRequest(new { error = "Section cannot be empty." });
    }

    var updated = await vectorStore.UpdateChunkSectionAsync(id, chunkId, body.Section, ct);
    return updated
        ? Results.NoContent()
        : Results.NotFound(new { error = "Resume or chunk not found." });
})
.WithName("UpdateResumeChunkSection")
.Produces(StatusCodes.Status204NoContent)
.Produces(StatusCodes.Status400BadRequest)
.Produces(StatusCodes.Status404NotFound);

app.MapPost("/resume/{id:guid}/projects", async (
    Guid id,
    [FromBody] ProjectSubmission project,
    IEmbeddingService embeddingService,
    IVectorStore vectorStore,
    CancellationToken ct) =>
{
    var resume = await vectorStore.GetResumeAsync(id, ct);
    if (resume is null)
    {
        return Results.NotFound(new { error = $"Resume '{id}' was not found." });
    }

    if (string.IsNullOrWhiteSpace(project.Name) || string.IsNullOrWhiteSpace(project.Description))
    {
        return Results.BadRequest(new { error = "Project name and description are required." });
    }

    var existingChunks = await vectorStore.GetResumeChunksAsync(id, ct);
    var nextIndex = existingChunks.Count == 0 ? 0 : existingChunks.Max(c => c.ChunkIndex) + 1;

    var combinedText = string.IsNullOrWhiteSpace(project.ReadmeText)
        ? $"Project: {project.Name}. Tech Stack: {project.TechStack}. {project.Description}"
        : $"Project: {project.Name}. Tech Stack: {project.TechStack}. {project.Description}\n{project.ReadmeText}";

    var chunk = new ResumeChunk
    {
        ChunkId = Guid.NewGuid(),
        ResumeId = id,
        Section = "projects",
        ChunkIndex = nextIndex,
        Content = combinedText.Trim(),
        Embedding = await embeddingService.EmbedAsync(combinedText.Trim(), ct)
    };

    await vectorStore.AddChunksAsync(id, new[] { chunk }, ct);
    return Results.Created($"/resume/{id}/chunks", new ResumeChunkDto(
        chunk.ChunkId,
        chunk.ResumeId,
        chunk.Section,
        chunk.ChunkIndex,
        chunk.Content));
})
.WithName("AddProjectToResume")
.Produces<ResumeChunkDto>(StatusCodes.Status201Created)
.Produces(StatusCodes.Status400BadRequest)
.Produces(StatusCodes.Status404NotFound);

app.MapDelete("/resume/{id:guid}", async (Guid id, IVectorStore vectorStore, CancellationToken ct) =>
{
    var deleted = await vectorStore.DeleteResumeAsync(id, ct);
    return deleted
        ? Results.NoContent()
        : Results.NotFound(new { error = $"Resume '{id}' was not found." });
})
.WithName("DeleteResume")
.Produces(StatusCodes.Status204NoContent)
.Produces(StatusCodes.Status404NotFound);

app.MapGet("/jobs/match", async (
    [FromQuery] Guid resumeId,
    [FromQuery] int? top,
    [FromQuery] string? location,
    [FromQuery] string? experienceLevel,
    [FromQuery] bool? includeExplanations,
    JobSeedService seedService,
    IJobMatcher matcher,
    CancellationToken ct) =>
{
    try
    {
        await seedService.EnsureSeededAsync(forceReimport: false, ct);
        var result = await matcher.MatchAsync(
            resumeId,
            top ?? 5,
            location,
            experienceLevel,
            includeExplanations ?? true,
            ct);
        return Results.Ok(result);
    }
    catch (KeyNotFoundException ex)
    {
        return Results.NotFound(new { error = ex.Message });
    }
})
.WithName("MatchJobs")
.Produces<JobMatchResponse>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound);

app.MapPost("/resume/tailor", async (
    [FromBody] TailorResumeRequest request,
    ITailorService tailorService,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.JobDescription))
    {
        return Results.BadRequest(new { error = "JobDescription is required." });
    }

    try
    {
        var tailored = await tailorService.TailorAsync(request, ct);
        return Results.Ok(tailored);
    }
    catch (KeyNotFoundException ex)
    {
        return Results.NotFound(new { error = ex.Message });
    }
})
.WithName("TailorResume")
.Produces<TailoredResumeResponse>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status400BadRequest)
.Produces(StatusCodes.Status404NotFound);

app.MapPost("/resume/tailor/pdf", (
    [FromBody] TailoredResumeResponse tailored,
    IPdfExportService pdfExportService) =>
{
    var bytes = pdfExportService.ExportTailoredResumePdf(tailored);
    return Results.File(bytes, "application/pdf", "tailored-resume.pdf");
})
.WithName("ExportTailoredResumePdf")
.Produces(StatusCodes.Status200OK, contentType: "application/pdf");

app.Run();

static async Task<UploadResumeResponse> SaveAndEmbedResumeAsync(
    Guid resumeId,
    string fileName,
    IReadOnlyList<ResumeChunk> chunks,
    IEmbeddingService embeddingService,
    IVectorStore vectorStore,
    CancellationToken ct)
{
    foreach (var chunk in chunks)
    {
        chunk.Embedding = await embeddingService.EmbedAsync(chunk.Content, ct);
    }

    await vectorStore.InitializeAsync(ct);
    var resume = new Resume
    {
        ResumeId = resumeId,
        FileName = fileName,
        CreatedAt = DateTimeOffset.UtcNow
    };
    await vectorStore.SaveResumeAsync(resume, chunks, ct);

    var dtoChunks = chunks
        .Select(c => new ResumeChunkDto(c.ChunkId, c.ResumeId, c.Section, c.ChunkIndex, c.Content))
        .ToList();

    return new UploadResumeResponse(
        resumeId,
        resume.FileName,
        dtoChunks.Count,
        dtoChunks);
}

public partial class Program;
