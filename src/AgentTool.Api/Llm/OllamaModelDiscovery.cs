using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace AgentTool.Api.Llm;

/// <summary>
/// Model discovery provider for Ollama
/// </summary>
public class OllamaModelDiscovery : IModelDiscoveryProvider
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OllamaModelDiscovery> _logger;

    public string ProviderName => "ollama";
    public bool SupportsModelListing => true;

    public OllamaModelDiscovery(HttpClient httpClient, string endpoint, ILogger<OllamaModelDiscovery> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        
        _httpClient.BaseAddress = new Uri(endpoint);
    }

    public async Task<ModelListResponse> ListModelsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync("api/tags", cancellationToken);
            response.EnsureSuccessStatusCode();

            var ollamaResponse = await response.Content.ReadFromJsonAsync<OllamaTagsResponse>(
                cancellationToken: cancellationToken);

            if (ollamaResponse?.Models == null)
                return new ModelListResponse();

            var models = ollamaResponse.Models.Select(m => new ModelInfo
            {
                Id = m.Name,
                DisplayName = m.Name,
                Object = "model",
                Created = m.ModifiedAt?.ToUnixTimeSeconds(),
                OwnedBy = "ollama",
                MaxInputTokens = InferContextWindow(m.Details?.Family),
                Capabilities = InferCapabilities(m.Details?.Families),
                Status = ModelStatus.Unloaded
            }).ToList();

            return new ModelListResponse
            {
                Object = "list",
                Data = models
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to list models from Ollama");
            return new ModelListResponse();
        }
    }

    private int? InferContextWindow(string? family)
    {
        return family?.ToLower() switch
        {
            "llama" => 4096,
            "llama2" => 4096,
            "llama3" => 8192,
            "mistral" => 8192,
            "mixtral" => 32768,
            "codellama" => 16384,
            _ => 4096
        };
    }

    private List<string> InferCapabilities(List<string>? families)
    {
        var capabilities = new List<string> { "chat" };

        if (families?.Contains("clip") == true)
            capabilities.Add("vision");

        if (families?.Any(f => f.Contains("code")) == true)
            capabilities.Add("code");

        return capabilities;
    }

    private class OllamaTagsResponse
    {
        [JsonPropertyName("models")]
        public List<OllamaModel>? Models { get; set; }
    }

    private class OllamaModel
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("modified_at")]
        public DateTimeOffset? ModifiedAt { get; set; }

        [JsonPropertyName("size")]
        public long? Size { get; set; }

        [JsonPropertyName("digest")]
        public string? Digest { get; set; }

        [JsonPropertyName("details")]
        public OllamaModelDetails? Details { get; set; }
    }

    private class OllamaModelDetails
    {
        [JsonPropertyName("format")]
        public string? Format { get; set; }

        [JsonPropertyName("family")]
        public string? Family { get; set; }

        [JsonPropertyName("families")]
        public List<string>? Families { get; set; }

        [JsonPropertyName("parameter_size")]
        public string? ParameterSize { get; set; }

        [JsonPropertyName("quantization_level")]
        public string? QuantizationLevel { get; set; }
    }
}
