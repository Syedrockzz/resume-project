using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ResumeRag.Core.Interfaces;
using ResumeRag.Infrastructure.Options;

namespace ResumeRag.Infrastructure.Embeddings;

public sealed class OllamaEmbeddingService : IEmbeddingService
{
    private readonly HttpClient _httpClient;
    private readonly OllamaOptions _options;
    private readonly ILogger<OllamaEmbeddingService> _logger;

    public OllamaEmbeddingService(
        HttpClient httpClient,
        IOptions<OllamaOptions> options,
        ILogger<OllamaEmbeddingService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<float[]> EmbedAsync(string text, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Text to embed cannot be empty.", nameof(text));
        }

        // Try Ollama's /api/embed endpoint first; fall back to /api/embeddings only if the route itself is missing.
        var modernRequest = new EmbedRequest(_options.EmbeddingModel, text);
        using var response = await _httpClient.PostAsJsonAsync("/api/embed", modernRequest, ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            if (body.Contains("not found", StringComparison.OrdinalIgnoreCase) &&
                body.Contains("model", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Ollama embedding model '{_options.EmbeddingModel}' is not installed. Run: ollama pull {_options.EmbeddingModel}");
            }

            _logger.LogDebug("/api/embed returned 404, falling back to /api/embeddings");
            return await EmbedLegacyAsync(text, ct);
        }

        if (!response.IsSuccessStatusCode)
        {
            var errBody = await response.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException(
                $"Ollama /api/embed failed ({(int)response.StatusCode}): {errBody}");
        }

        var payload = await response.Content.ReadFromJsonAsync<EmbedResponse>(ct)
            ?? throw new InvalidOperationException("Ollama returned an empty embedding response.");

        if (payload.Embeddings is null || payload.Embeddings.Count == 0 || payload.Embeddings[0].Length == 0)
        {
            throw new InvalidOperationException("Ollama /api/embed returned no embedding vectors.");
        }

        return payload.Embeddings[0];
    }

    private async Task<float[]> EmbedLegacyAsync(string text, CancellationToken ct)
    {
        var legacyRequest = new LegacyEmbedRequest(_options.EmbeddingModel, text);
        using var response = await _httpClient.PostAsJsonAsync("/api/embeddings", legacyRequest, ct);

        if (!response.IsSuccessStatusCode)
        {
            var errBody = await response.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException(
                $"Ollama /api/embeddings failed ({(int)response.StatusCode}): {errBody}");
        }

        var payload = await response.Content.ReadFromJsonAsync<LegacyEmbedResponse>(ct)
            ?? throw new InvalidOperationException("Ollama returned an empty legacy embedding response.");

        if (payload.Embedding is null || payload.Embedding.Length == 0)
        {
            throw new InvalidOperationException("Ollama /api/embeddings returned no embedding vector.");
        }

        return payload.Embedding;
    }

    private sealed record EmbedRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("input")] string Input);

    private sealed record EmbedResponse(
        [property: JsonPropertyName("embeddings")] List<float[]>? Embeddings);

    private sealed record LegacyEmbedRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("prompt")] string Prompt);

    private sealed record LegacyEmbedResponse(
        [property: JsonPropertyName("embedding")] float[]? Embedding);
}
