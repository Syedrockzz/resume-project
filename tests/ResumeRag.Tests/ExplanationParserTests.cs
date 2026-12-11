using ResumeRag.Core.Models;
using ResumeRag.Infrastructure.Export;
using ResumeRag.Infrastructure.Llm;
using Xunit;

namespace ResumeRag.Tests;

public sealed class ExplanationParserTests
{
    [Fact]
    public void ParseExplanation_ExtractsWhyEvidenceAndGaps()
    {
        const string llmOutput = """
            1. WHY IT FITS: The candidate lists C# and .NET Core in [1] and built React APIs in [2].
            2. MATCHING EVIDENCE:
            - C# and ASP.NET Core [1]
            - React and TypeScript [2]
            3. GAPS:
            - Kubernetes
            - Terraform
            """;

        var parsed = OllamaExplanationService.ParseExplanation(llmOutput);

        Assert.Contains("[1]", parsed.WhyItFits);
        Assert.Equal(2, parsed.MatchingEvidence.Count);
        Assert.Equal(2, parsed.Gaps.Count);
        Assert.Contains("Kubernetes", parsed.Gaps);
    }

    [Fact]
    public void ParseExplanation_NoneFoundGaps_ReturnsEmptyList()
    {
        const string llmOutput = """
            1. WHY IT FITS: Strong match based on [1].
            2. MATCHING EVIDENCE:
            - Python and FastAPI [1]
            3. GAPS: None found
            """;

        var parsed = OllamaExplanationService.ParseExplanation(llmOutput);

        Assert.Empty(parsed.Gaps);
    }

    [Fact]
    public void ParseTailoredOutput_ExtractsCitationsPerBullet()
    {
        const string llmOutput = """
            SUMMARY:
            Backend engineer experienced in .NET and RAG pipelines [1].

            SKILLS:
            - C#, .NET 8, PostgreSQL, pgvector [1]

            EXPERIENCE & PROJECTS:
            - Built document chunking and retrieval pipelines using Ollama [2]
            """;

        var sources = new[]
        {
            new MatchEvidence { Citation = 1, ChunkId = Guid.NewGuid(), Section = "skills", Text = "C#, .NET 8", Similarity = 0.88 },
            new MatchEvidence { Citation = 2, ChunkId = Guid.NewGuid(), Section = "projects", Text = "Ollama RAG", Similarity = 0.85 }
        };

        var result = OllamaTailorService.ParseTailoredOutput(Guid.NewGuid(), "AI Engineer", llmOutput, sources);

        Assert.Contains("[1]", result.Summary);
        Assert.Equal(2, result.Sections.Count);
        Assert.Contains(1, result.Sections[0].Bullets[0].Citations);
        Assert.Contains(2, result.Sections[1].Bullets[0].Citations);
    }

    [Theory]
    [InlineData("Built the API [1].", "Built the API.")]
    [InlineData("Built the API [1][2].", "Built the API.")]
    [InlineData("Built the API [1-3].", "Built the API.")]
    [InlineData("Uses [Python] and C#.", "Uses [Python] and C#.")]
    public void StripCitations_RemovesOnlyNumericCitations(string input, string expected)
    {
        Assert.Equal(expected, QuestPdfExportService.StripCitations(input));
    }

    [Theory]
    [InlineData("classic-ats")]
    [InlineData("projects-first")]
    public void ExportTailoredResumePdf_GeneratesPdf(string templateId)
    {
        var tailored = new TailoredResumeResponse
        {
            ResumeId = Guid.NewGuid(),
            TargetTitle = "Software Engineer",
            Summary = "Engineer with C# experience [1].",
            Sections = Array.Empty<TailoredSection>(),
            Document = new ResumeDocument
            {
                Header = new ResumeHeader { Name = "Test Candidate" },
                Summary = "Engineer with C# experience [1].",
                Skills = new[] { "C#", ".NET" },
                TemplateId = templateId
            }
        };

        var pdf = new QuestPdfExportService().ExportTailoredResumePdf(tailored);

        Assert.NotEmpty(pdf);
        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, Math.Min(pdf.Length, 4)));
    }
}
