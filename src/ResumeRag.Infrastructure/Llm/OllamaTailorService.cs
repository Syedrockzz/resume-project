using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ResumeRag.Core.Interfaces;
using ResumeRag.Core.Models;
using ResumeRag.Infrastructure.Options;

namespace ResumeRag.Infrastructure.Llm;

public sealed partial class OllamaTailorService : ITailorService
{
    private readonly HttpClient _httpClient;
    private readonly IEmbeddingService _embeddingService;
    private readonly IVectorStore _vectorStore;
    private readonly OllamaOptions _options;
    private readonly ILogger<OllamaTailorService> _logger;

    public OllamaTailorService(
        HttpClient httpClient,
        IEmbeddingService embeddingService,
        IVectorStore vectorStore,
        IOptions<OllamaOptions> options,
        ILogger<OllamaTailorService> logger)
    {
        _httpClient = httpClient;
        _embeddingService = embeddingService;
        _vectorStore = vectorStore;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<TailoredResumeResponse> TailorAsync(TailorResumeRequest request, CancellationToken ct = default)
    {
        var resume = await _vectorStore.GetResumeAsync(request.ResumeId, ct);
        if (resume is null)
        {
            throw new KeyNotFoundException($"Resume '{request.ResumeId}' was not found.");
        }

        var jobEmbedding = await _embeddingService.EmbedAsync(request.JobDescription, ct);
        var sources = await _vectorStore.FindRelevantChunksAsync(request.ResumeId, jobEmbedding, 8, ct);
        var chunks = await _vectorStore.GetResumeChunksAsync(request.ResumeId, ct);

        var targetTitle = string.IsNullOrWhiteSpace(request.TargetTitle)
            ? "Target Role"
            : request.TargetTitle.Trim();

        if (sources.Count == 0)
        {
            var document = BuildResumeDocument(chunks, targetTitle, "No resume chunks were available to tailor against this job description.", request.TemplateId);
            return new TailoredResumeResponse
            {
                ResumeId = request.ResumeId,
                TargetTitle = targetTitle,
                Summary = "No resume chunks were available to tailor against this job description.",
                Sections = Array.Empty<TailoredSection>(),
                Sources = Array.Empty<MatchEvidence>(),
                Document = document
            };
        }

        var prompt = BuildPrompt(targetTitle, request.JobDescription, sources);

        try
        {
            var chatRequest = new ChatRequest(
                _options.ChatModel,
                new[] { new ChatMessage("user", prompt) },
                Stream: false,
                new ChatOptions(_options.Temperature));

            using var response = await _httpClient.PostAsJsonAsync("/api/chat", chatRequest, ct);
            response.EnsureSuccessStatusCode();

            var payload = await response.Content.ReadFromJsonAsync<ChatResponse>(ct);
            var raw = payload?.Message?.Content;
            if (!string.IsNullOrWhiteSpace(raw))
            {
                var parsed = ParseTailoredOutput(request.ResumeId, targetTitle, raw, sources);
                return WithDocument(
                    parsed,
                    BuildResumeDocument(chunks, targetTitle, parsed.Summary, request.TemplateId));
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "Ollama tailor call failed for resume {ResumeId}; returning grounded fallback.", request.ResumeId);
        }

        var fallback = BuildFallbackTailoredResume(request.ResumeId, targetTitle, sources);
        return WithDocument(
            fallback,
            BuildResumeDocument(chunks, targetTitle, fallback.Summary, request.TemplateId));
    }

    private static TailoredResumeResponse WithDocument(TailoredResumeResponse response, ResumeDocument document) =>
        new()
        {
            ResumeId = response.ResumeId,
            TargetTitle = response.TargetTitle,
            Summary = response.Summary,
            Sections = response.Sections,
            Sources = response.Sources,
            Document = document
        };

    private static string BuildPrompt(
        string targetTitle,
        string jobDescription,
        IReadOnlyList<MatchEvidence> sources)
    {
        var sb = new StringBuilder();
        foreach (var src in sources)
        {
            sb.AppendLine($"[{src.Citation}] ({src.Section}) {src.Text}");
        }

        return $"""
            Write resume bullet points for the job below using ONLY the facts in the source excerpts.
            Never add skills, tools, metrics or employers that are not in the excerpts.
            If a requirement is not supported, leave it out instead of guessing.
            After each bullet, add the source number in brackets, for example [3].

            TARGET ROLE: {targetTitle}
            JOB DESCRIPTION:
            {jobDescription}

            SOURCE EXCERPTS:
            {sb.ToString().TrimEnd()}

            Format your answer strictly as:
            SUMMARY:
            2 concise sentences tailored to the target role with citations like [1].

            SKILLS:
            - bullet [n]

            EXPERIENCE & PROJECTS:
            - bullet [n]
            """;
    }

    private static ResumeDocument BuildResumeDocument(
        IReadOnlyList<ResumeChunk> chunks,
        string targetTitle,
        string summary,
        string templateId)
    {
        var summaryChunk = chunks.FirstOrDefault(c => c.Section.Equals("summary", StringComparison.OrdinalIgnoreCase));
        var skillsChunk = chunks.FirstOrDefault(c => c.Section.Equals("skills", StringComparison.OrdinalIgnoreCase));
        var educationChunk = chunks.FirstOrDefault(c => c.Section.Equals("education", StringComparison.OrdinalIgnoreCase));

        var headerName = string.Empty;
        var city = (string?)null;
        var email = (string?)null;
        var phone = (string?)null;
        var linkedIn = (string?)null;
        var github = (string?)null;
        if (summaryChunk is not null)
        {
            var summaryText = summaryChunk.Content.Trim();
            var dashIndex = summaryText.IndexOf(" — Target role:", StringComparison.Ordinal);
            headerName = dashIndex > 0 ? summaryText[..dashIndex].Trim() : string.Empty;

            var cityMarker = "City: ";
            var cityIndex = summaryText.IndexOf(cityMarker, StringComparison.OrdinalIgnoreCase);
            if (cityIndex >= 0)
            {
                city = ExtractLabelValue(summaryText, "City:");
            }
            email = ExtractLabelValue(summaryText, "Email:");
            phone = ExtractLabelValue(summaryText, "Phone:");
            linkedIn = ExtractLabelValue(summaryText, "LinkedIn:");
            github = ExtractLabelValue(summaryText, "GitHub or portfolio:");
        }

        var skills = skillsChunk is null
            ? Array.Empty<string>()
            : skillsChunk.Content
                .Replace("Skills:", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

        var education = educationChunk is null
            ? Array.Empty<ResumeEducationEntry>()
            : new[] { ParseEducation(educationChunk.Content) };

        var experience = chunks
            .Where(c => c.Section.Equals("experience", StringComparison.OrdinalIgnoreCase))
            .Select(c => ParseExperience(c.Content))
            .Where(c => !string.IsNullOrWhiteSpace(c.Title))
            .ToArray();

        var projects = chunks
            .Where(c => c.Section.Equals("projects", StringComparison.OrdinalIgnoreCase))
            .Select(c => ParseProject(c.Content))
            .Where(c => !string.IsNullOrWhiteSpace(c.Title))
            .ToArray();

        if (string.IsNullOrWhiteSpace(headerName) && chunks.Count > 0)
        {
            headerName = string.Empty;
        }

        return new ResumeDocument
        {
            Header = new ResumeHeader
            {
                Name = headerName,
                Email = email,
                Phone = phone,
                City = city,
                LinkedIn = linkedIn,
                GitHubOrPortfolio = github
            },
            Summary = summary,
            Skills = skills,
            Experience = experience,
            Projects = projects,
            Education = education,
            TemplateId = string.Equals(templateId, "projects-first", StringComparison.OrdinalIgnoreCase)
                ? "projects-first"
                : "classic-ats"
        };
    }

    private static string? ExtractLabelValue(string text, string label)
    {
        var index = text.IndexOf(label, StringComparison.OrdinalIgnoreCase);
        if (index < 0) return null;
        var valueStart = index + label.Length;
        var valueEnd = text.IndexOf('.', valueStart);
        var value = (valueEnd >= valueStart ? text[valueStart..valueEnd] : text[valueStart..]).Trim();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static ResumeEducationEntry ParseEducation(string content)
    {
        var text = content.Replace("Education:", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
        var parts = text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var dates = parts.FirstOrDefault(p => p.StartsWith("Class of ", StringComparison.OrdinalIgnoreCase));
        var institution = parts.Length > 1 ? parts[1] : string.Empty;
        var degree = parts.Length > 0 ? parts[0] : text;

        return new ResumeEducationEntry
        {
            Degree = degree,
            Institution = institution,
            Dates = dates
        };
    }

    private static ResumeExperienceEntry ParseExperience(string content)
    {
        var text = content.Replace("Current or latest role:", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
        return new ResumeExperienceEntry
        {
            Title = text,
            Organization = string.Empty,
            Details = Array.Empty<string>()
        };
    }

    private static ResumeExperienceEntry ParseProject(string content)
    {
        var name = "Project";
        var description = content.Trim();
        var projectMarker = "Project: ";
        var toolsMarker = "Tools used: ";

        var projectIndex = content.IndexOf(projectMarker, StringComparison.OrdinalIgnoreCase);
        if (projectIndex >= 0)
        {
            var nameStart = projectIndex + projectMarker.Length;
            var nameEnd = content.IndexOf('.', nameStart);
            if (nameEnd >= nameStart)
            {
                name = content[nameStart..nameEnd].Trim();
            }
        }

        var tools = string.Empty;
        var toolsIndex = content.IndexOf(toolsMarker, StringComparison.OrdinalIgnoreCase);
        if (toolsIndex >= 0)
        {
            var toolsStart = toolsIndex + toolsMarker.Length;
            var toolsEnd = content.IndexOf('.', toolsStart);
            tools = toolsEnd >= toolsStart
                ? content[toolsStart..toolsEnd].Trim()
                : content[toolsStart..].Trim();
        }

        var detail = content;
        if (!string.IsNullOrWhiteSpace(tools))
        {
            detail = $"{detail} (Tools: {tools})";
        }

        return new ResumeExperienceEntry
        {
            Title = name,
            Organization = string.Empty,
            Details = new[] { description }
        };
    }

    public static TailoredResumeResponse ParseTailoredOutput(
        Guid resumeId,
        string targetTitle,
        string raw,
        IReadOnlyList<MatchEvidence> sources)
    {
        var normalized = raw.Replace("\r\n", "\n").Trim();
        var summaryMatch = SummaryRegex().Match(normalized);
        var skillsMatch = SkillsRegex().Match(normalized);
        var expMatch = ExperienceRegex().Match(normalized);

        var summary = summaryMatch.Success
            ? summaryMatch.Groups[1].Value.Trim()
            : "Tailored summary grounded in retrieved resume excerpts.";

        var sections = new List<TailoredSection>();
        if (skillsMatch.Success)
        {
            var bullets = ParseBullets(skillsMatch.Groups[1].Value);
            if (bullets.Count > 0)
            {
                sections.Add(new TailoredSection { Title = "Relevant Skills", Bullets = bullets });
            }
        }

        if (expMatch.Success)
        {
            var bullets = ParseBullets(expMatch.Groups[1].Value);
            if (bullets.Count > 0)
            {
                sections.Add(new TailoredSection { Title = "Experience & Projects", Bullets = bullets });
            }
        }

        if (sections.Count == 0)
        {
            var fallbackBullets = ParseBullets(normalized);
            if (fallbackBullets.Count > 0)
            {
                sections.Add(new TailoredSection { Title = "Tailored Highlights", Bullets = fallbackBullets });
            }
        }

        return new TailoredResumeResponse
        {
            ResumeId = resumeId,
            TargetTitle = targetTitle,
            Summary = summary,
            Sections = sections,
            Sources = sources
        };
    }

    private static TailoredResumeResponse BuildFallbackTailoredResume(
        Guid resumeId,
        string targetTitle,
        IReadOnlyList<MatchEvidence> sources)
    {
        var grouped = sources
            .GroupBy(s => s.Section)
            .Select(g => new TailoredSection
            {
                Title = char.ToUpperInvariant(g.Key[0]) + g.Key[1..],
                Bullets = g.Select(item => new TailoredBullet
                {
                    Text = $"{item.Text.Trim()} [{item.Citation}]",
                    Citations = new[] { item.Citation }
                }).ToList()
            })
            .ToList();

        return new TailoredResumeResponse
        {
            ResumeId = resumeId,
            TargetTitle = targetTitle,
            Summary = $"Relevant background retrieved from {sources.Count} resume excerpts for {targetTitle} [1].",
            Sections = grouped,
            Sources = sources
        };
    }

    private static List<TailoredBullet> ParseBullets(string block)
    {
        var bullets = new List<TailoredBullet>();
        foreach (var line in block.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var cleaned = BulletStartRegex().Replace(line, string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(cleaned))
            {
                continue;
            }

            var citations = CitationRegex().Matches(cleaned)
                .Select(m => int.TryParse(m.Groups[1].Value, out var n) ? n : 0)
                .Where(n => n > 0)
                .Distinct()
                .ToList();

            bullets.Add(new TailoredBullet
            {
                Text = cleaned,
                Citations = citations
            });
        }
        return bullets;
    }

    [GeneratedRegex(@"SUMMARY\s*:?\s*(.*?)(?=\n\s*(?:SKILLS|EXPERIENCE|PROJECTS)\s*:?|\z)", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex SummaryRegex();

    [GeneratedRegex(@"SKILLS\s*:?\s*(.*?)(?=\n\s*(?:EXPERIENCE|PROJECTS)\s*:?|\z)", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex SkillsRegex();

    [GeneratedRegex(@"EXPERIENCE(?:\s*&\s*PROJECTS)?\s*:?\s*(.*)\z", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex ExperienceRegex();

    [GeneratedRegex(@"^[-*•\d.)\s]+")]
    private static partial Regex BulletStartRegex();

    [GeneratedRegex(@"\[(\d+)\]")]
    private static partial Regex CitationRegex();

    private sealed record ChatRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("messages")] ChatMessage[] Messages,
        [property: JsonPropertyName("stream")] bool Stream,
        [property: JsonPropertyName("options")] ChatOptions Options);

    private sealed record ChatMessage(
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("content")] string Content);

    private sealed record ChatOptions(
        [property: JsonPropertyName("temperature")] double Temperature);

    private sealed record ChatResponse(
        [property: JsonPropertyName("message")] ChatMessage? Message);
}
