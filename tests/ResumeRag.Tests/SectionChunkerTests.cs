using ResumeRag.Infrastructure.Chunking;
using Xunit;

namespace ResumeRag.Tests;

public sealed class SectionChunkerTests
{
    private readonly SectionChunker _chunker = new();

    [Fact]
    public void Chunk_DetectsStandardHeadings_AndPreservesSectionNames()
    {
        var resumeId = Guid.NewGuid();
        var text = """
            Technical Skills
            C#, .NET 8, ASP.NET Core, PostgreSQL, pgvector, React, TypeScript

            Work Experience
            Backend Engineer at Acme Corp (2023-2025)
            Built REST APIs and document processing pipelines in C#.

            Projects
            ResumeRag - Local RAG pipeline using Ollama and pgvector.

            Education
            B.Tech in Computer Science
            """;

        var chunks = _chunker.Chunk(resumeId, text);

        Assert.Equal(4, chunks.Count);
        Assert.Contains(chunks, c => c.Section == "skills" && c.Content.Contains("PostgreSQL"));
        Assert.Contains(chunks, c => c.Section == "experience" && c.Content.Contains("Acme Corp"));
        Assert.Contains(chunks, c => c.Section == "projects" && c.Content.Contains("ResumeRag"));
        Assert.Contains(chunks, c => c.Section == "education" && c.Content.Contains("Computer Science"));
    }

    [Fact]
    public void Chunk_WithoutHeadings_FallsBackToGeneralSection()
    {
        var resumeId = Guid.NewGuid();
        var text = "Software developer experienced in C#, ASP.NET Core, SQL Server, React, and Docker deployments.";

        var chunks = _chunker.Chunk(resumeId, text);

        Assert.Single(chunks);
        Assert.Equal("general", chunks[0].Section);
        Assert.Contains("ASP.NET Core", chunks[0].Content);
    }

    [Fact]
    public void Chunk_LongSection_SplitsIntoOverlappingWordWindows()
    {
        var resumeId = Guid.NewGuid();
        var words = Enumerable.Range(1, 350).Select(i => $"word{i}");
        var text = $"Experience\n{string.Join(' ', words)}";

        var chunks = _chunker.Chunk(resumeId, text);

        Assert.True(chunks.Count >= 2);
        Assert.All(chunks, c => Assert.Equal("experience", c.Section));
    }

    [Fact]
    public void Chunk_EmptyInput_ReturnsEmpty()
    {
        var chunks = _chunker.Chunk(Guid.NewGuid(), "   \n  ");
        Assert.Empty(chunks);
    }
}
