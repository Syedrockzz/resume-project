using System.Text.RegularExpressions;
using ResumeRag.Core.Interfaces;
using ResumeRag.Core.Models;

namespace ResumeRag.Infrastructure.Chunking;

public sealed partial class SectionChunker : IChunker
{
    private const int DefaultTargetWords = 200;
    private const int DefaultMaxWords = 260;
    private const int DefaultOverlapWords = 30;

    private static readonly Dictionary<string, string> HeadingMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["skills"] = "skills",
        ["technical skills"] = "skills",
        ["core competencies"] = "skills",
        ["technologies"] = "skills",
        ["tools & technologies"] = "skills",
        ["experience"] = "experience",
        ["work experience"] = "experience",
        ["professional experience"] = "experience",
        ["employment"] = "experience",
        ["employment history"] = "experience",
        ["internships"] = "experience",
        ["projects"] = "projects",
        ["personal projects"] = "projects",
        ["key projects"] = "projects",
        ["academic projects"] = "projects",
        ["education"] = "education",
        ["academic background"] = "education",
        ["qualifications"] = "education",
        ["summary"] = "summary",
        ["professional summary"] = "summary",
        ["profile"] = "summary",
        ["objective"] = "summary",
        ["about"] = "summary",
        ["certifications"] = "certifications",
        ["certificates"] = "certifications",
        ["achievements"] = "achievements",
        ["awards"] = "achievements",
        ["publications"] = "publications"
    };

    public IReadOnlyList<ResumeChunk> Chunk(Guid resumeId, string rawText)
    {
        if (string.IsNullOrWhiteSpace(rawText))
        {
            return Array.Empty<ResumeChunk>();
        }

        var lines = rawText
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Split('\n');

        var sections = ExtractSections(lines);
        var chunks = new List<ResumeChunk>();
        var chunkIndex = 0;

        foreach (var (sectionName, content) in sections)
        {
            var trimmed = content.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                continue;
            }

            foreach (var piece in SplitIntoWordWindows(trimmed, DefaultTargetWords, DefaultMaxWords, DefaultOverlapWords))
            {
                chunks.Add(new ResumeChunk
                {
                    ChunkId = Guid.NewGuid(),
                    ResumeId = resumeId,
                    Section = sectionName,
                    ChunkIndex = chunkIndex++,
                    Content = piece
                });
            }
        }

        return chunks;
    }

    private static List<(string Section, string Content)> ExtractSections(string[] lines)
    {
        var result = new List<(string Section, string Content)>();
        var currentSection = "summary";
        var buffer = new List<string>();
        var detectedHeadingCount = 0;

        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (TryMatchHeading(line, out var normalizedSection, out var trailingContent))
            {
                detectedHeadingCount++;
                if (buffer.Count > 0)
                {
                    var text = string.Join("\n", buffer).Trim();
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        result.Add((currentSection, text));
                    }
                    buffer.Clear();
                }

                currentSection = normalizedSection;
                if (!string.IsNullOrWhiteSpace(trailingContent))
                {
                    buffer.Add(trailingContent);
                }
            }
            else
            {
                buffer.Add(rawLine);
            }
        }

        if (buffer.Count > 0)
        {
            var remaining = string.Join("\n", buffer).Trim();
            if (!string.IsNullOrWhiteSpace(remaining))
            {
                result.Add((currentSection, remaining));
            }
        }

        // Fall back to fixed-size "general" chunks when a resume has no clear headings.
        if (detectedHeadingCount == 0)
        {
            var combined = string.Join("\n", result.Select(r => r.Content)).Trim();
            return string.IsNullOrWhiteSpace(combined)
                ? new List<(string, string)>()
                : new List<(string, string)> { ("general", combined) };
        }

        return result;
    }

    private static bool TryMatchHeading(string line, out string normalizedSection, out string trailingContent)
    {
        normalizedSection = string.Empty;
        trailingContent = string.Empty;

        if (string.IsNullOrWhiteSpace(line) || line.Length > 60)
        {
            return false;
        }

        // Strip markdown hashes, decorative symbols, and trailing colons (e.g. "## Technical Skills:")
        var cleaned = HeadingPrefixRegex().Replace(line, string.Empty).Trim();
        var colonIndex = cleaned.IndexOf(':');
        if (colonIndex > 0)
        {
            var left = cleaned[..colonIndex].Trim();
            var right = cleaned[(colonIndex + 1)..].Trim();
            if (HeadingMap.TryGetValue(left, out var mapped))
            {
                normalizedSection = mapped;
                trailingContent = right;
                return true;
            }
        }

        var candidate = cleaned.TrimEnd(':', '-', '—', '_').Trim();
        if (HeadingMap.TryGetValue(candidate, out var directMapped))
        {
            normalizedSection = directMapped;
            return true;
        }

        return false;
    }

    private static IEnumerable<string> SplitIntoWordWindows(
        string text,
        int targetWords,
        int maxWords,
        int overlapWords)
    {
        var words = WhitespaceRegex().Split(text.Trim())
            .Where(w => !string.IsNullOrWhiteSpace(w))
            .ToArray();

        if (words.Length <= maxWords)
        {
            yield return text.Trim();
            yield break;
        }

        var step = Math.Max(1, targetWords - overlapWords);
        var start = 0;

        while (start < words.Length)
        {
            var count = Math.Min(targetWords, words.Length - start);
            if (words.Length - (start + count) <= overlapWords)
            {
                count = words.Length - start;
            }

            yield return string.Join(' ', words.Skip(start).Take(count));

            if (start + count >= words.Length)
            {
                break;
            }

            start += step;
        }
    }

    [GeneratedRegex(@"^[#*\-\s•]+")]
    private static partial Regex HeadingPrefixRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
