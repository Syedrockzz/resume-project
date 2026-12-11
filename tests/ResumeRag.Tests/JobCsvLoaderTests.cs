using ResumeRag.Infrastructure.Data;
using Xunit;

namespace ResumeRag.Tests;

public sealed class JobCsvLoaderTests
{
    [Fact]
    public void LoadFromReader_ParsesValidCsvRows_AndBuildsEmbeddingText()
    {
        const string csv = """
            JobId,Title,Company,Location,Skills,Description,ExperienceLevel
            J001,Software Engineer - Document Processing,Zenith Software,Bengaluru,C#; .NET; PDF,"Develop libraries for PDF processing.",Fresher (0-1 yrs)
            J002,AI Engineer - RAG,Nova Fintech,Coimbatore,Python; RAG; embeddings,"Build RAG pipelines.",Fresher (0-1 yrs)
            """;

        var loader = new JobCsvLoader();
        using var reader = new StringReader(csv);

        var jobs = loader.LoadFromReader(reader);

        Assert.Equal(2, jobs.Count);
        Assert.Equal("J001", jobs[0].JobId);
        Assert.Equal("Zenith Software", jobs[0].Company);
        Assert.Equal(
            "Software Engineer - Document Processing. Skills: C#; .NET; PDF. Develop libraries for PDF processing.",
            jobs[0].ToEmbeddingText());
    }
}
