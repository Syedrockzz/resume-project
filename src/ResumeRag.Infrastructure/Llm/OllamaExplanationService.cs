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

public sealed partial class OllamaExplanationService : IExplanationService
{
    private readonly HttpClient _httpClient;
    private readonly OllamaOptions _options;
    private readonly ILogger<OllamaExplanationService> _logger;

    public OllamaExplanationService(
        HttpClient httpClient,
        IOptions<OllamaOptions> options,
        ILogger<OllamaExplanationService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<JobExplanation> ExplainAsync(
        Job job,
        IReadOnlyList<MatchEvidence> evidence,
        CancellationToken ct = default)
    {
        if (evidence.Count == 0)
        {
            return new JobExplanation
            {
                WhyItFits = "No supporting resume excerpts were retrieved for this role.",
                MatchingEvidence = Array.Empty<string>(),
                Gaps = new[] { job.Skills }
            };
        }

        var prompt = BuildPrompt(job, evidence);

        try
        {
            var request = new ChatRequest(
                _options.ChatModel,
                new[] { new ChatMessage("user", prompt) },
                Stream: false,
                new ChatOptions(_options.Temperature));

            using var response = await _httpClient.PostAsJsonAsync("/api/chat", request, ct);
            response.EnsureSuccessStatusCode();

            var payload = await response.Content.ReadFromJsonAsync<ChatResponse>(ct);
            var rawText = payload?.Message?.Content;

            if (!string.IsNullOrWhiteSpace(rawText))
            {
                return ParseExplanation(rawText);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "Ollama chat call failed for job {JobId}; returning deterministic grounded fallback.", job.JobId);
        }

        return BuildFallbackExplanation(job, evidence);
    }

    public static string BuildPrompt(Job job, IReadOnlyList<MatchEvidence> evidence)
    {
        var excerptsBuilder = new StringBuilder();
        foreach (var item in evidence)
        {
            excerptsBuilder.AppendLine($"[{item.Citation}] ({item.Section}) {item.Text}");
        }

        return $"""
            You are a careful career assistant. Use ONLY the resume excerpts below.
            Do not invent skills, tools, employers, numbers or experience.

            JOB
            Title: {job.Title}
            Skills: {job.Skills}
            Description: {job.Description}

            RESUME EXCERPTS
            {excerptsBuilder.ToString().TrimEnd()}

            Return:
            1. WHY IT FITS: 2 to 3 sentences, citing excerpts like [1].
            2. MATCHING EVIDENCE: the specific skills or experience that match.
            3. GAPS: job requirements that the excerpts do not show. If none, say "None found".
            """;
    }

    public static JobExplanation ParseExplanation(string rawText)
    {
        var normalized = rawText.Replace("\r\n", "\n").Trim();

        var whyMatch = WhySectionRegex().Match(normalized);
        var evidenceMatch = EvidenceSectionRegex().Match(normalized);
        var gapsMatch = GapsSectionRegex().Match(normalized);

        var whyText = whyMatch.Success
            ? CleanBlock(whyMatch.Groups[1].Value)
            : normalized;

        var matchingEvidence = evidenceMatch.Success
            ? ParseListItems(evidenceMatch.Groups[1].Value)
            : Array.Empty<string>();

        var gaps = gapsMatch.Success
            ? ParseListItems(gapsMatch.Groups[1].Value)
            : Array.Empty<string>();

        if (gaps.Count == 1 && gaps[0].Contains("none found", StringComparison.OrdinalIgnoreCase))
        {
            gaps = Array.Empty<string>();
        }

        return new JobExplanation
        {
            WhyItFits = whyText,
            MatchingEvidence = matchingEvidence,
            Gaps = gaps
        };
    }

    private static JobExplanation BuildFallbackExplanation(Job job, IReadOnlyList<MatchEvidence> evidence)
    {
        var topSections = string.Join(", ", evidence.Select(e => $"[{e.Citation}] {e.Section}"));
        var resumeText = string.Join(" ", evidence.Select(e => e.Text));

        var jobSkills = job.Skills
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        var matchedSkills = jobSkills
            .Where(skill => resumeText.Contains(skill, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var missingSkills = jobSkills
            .Where(skill => !resumeText.Contains(skill, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var why = matchedSkills.Count > 0
            ? $"Retrieved resume excerpts ({topSections}) demonstrate experience with {string.Join(", ", matchedSkills)} relevant to {job.Title}."
            : $"Retrieved resume excerpts ({topSections}) align semantically with the responsibilities of {job.Title}.";

        return new JobExplanation
        {
            WhyItFits = why,
            MatchingEvidence = matchedSkills.Select(s => $"{s} [1]").ToList(),
            Gaps = missingSkills
        };
    }

    private static string CleanBlock(string value) =>
        WhitespaceRegex().Replace(value.Trim(), " ");

    private static IReadOnlyList<string> ParseListItems(string block)
    {
        var lines = block.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var items = new List<string>();

        foreach (var line in lines)
        {
            var cleaned = BulletPrefixRegex().Replace(line, string.Empty).Trim();
            if (!string.IsNullOrWhiteSpace(cleaned))
            {
                items.Add(cleaned);
            }
        }

        if (items.Count == 1 && items[0].Contains(',') && !items[0].Contains('['))
        {
            return items[0]
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();
        }

        return items;
    }

    [GeneratedRegex(@"(?:1\.\s*)?WHY IT FITS\s*:?\s*(.*?)(?=(?:\n\s*(?:2\.\s*)?MATCHING EVIDENCE\s*:?)|\z)", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex WhySectionRegex();

    [GeneratedRegex(@"(?:2\.\s*)?MATCHING EVIDENCE\s*:?\s*(.*?)(?=(?:\n\s*(?:3\.\s*)?GAPS\s*:?)|\z)", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex EvidenceSectionRegex();

    [GeneratedRegex(@"(?:3\.\s*)?GAPS\s*:?\s*(.*)\z", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex GapsSectionRegex();

    [GeneratedRegex(@"^[-*•\d.)\s]+")]
    private static partial Regex BulletPrefixRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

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
