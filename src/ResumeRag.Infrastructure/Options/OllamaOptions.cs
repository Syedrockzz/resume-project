namespace ResumeRag.Infrastructure.Options;

public sealed class OllamaOptions
{
    public const string SectionName = "Ollama";

    public string BaseUrl { get; set; } = "http://localhost:11434";
    public string EmbeddingModel { get; set; } = "nomic-embed-text";
    public string ChatModel { get; set; } = "llama3.1:8b";
    public double Temperature { get; set; } = 0.1;
    public int VectorDimensions { get; set; } = 768;
}

public sealed class DatabaseOptions
{
    public const string SectionName = "ConnectionStrings";
    public string Postgres { get; set; } = "Host=localhost;Port=5432;Database=resumerag;Username=resumerag;Password=change_me";
}
