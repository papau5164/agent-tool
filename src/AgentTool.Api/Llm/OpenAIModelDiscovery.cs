using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AgentTool.Api.Llm;

/// <summary>
/// Model discovery provider for OpenAI API
/// </summary>
public class OpenAIModelDiscovery : IModelDiscoveryProvider
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly ILogger<OpenAIModelDiscovery> _logger;

    public string ProviderName => "openai";
    public bool SupportsModelListing => true;

    public OpenAIModelDiscovery(HttpClient httpClient, string apiKey, ILogger<OpenAIModelDiscovery> logger)
    {
        _httpClient = httpClient;
        _apiKey = apiKey;
        _logger = logger;
        
        _httpClient.BaseAddress = new Uri("https://api.openai.com/v1/");
        _httpClient.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _apiKey);
    }

    public async Task<ModelListResponse> ListModelsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync("models", cancellationToken);
            response.EnsureSuccessStatusCode();

            var openAIResponse = await response.Content.ReadFromJsonAsync<OpenAIModelsResponse>(
                cancellationToken: cancellationToken);

            if (openAIResponse?.Data == null)
                return new ModelListResponse();

            var models = openAIResponse.Data.Select(m => new ModelInfo
            {
                Id = m.Id,
                DisplayName = m.Id,
                Object = m.Object,
                Created = m.Created,
                OwnedBy = m.OwnedBy,
                Capabilities = InferCapabilities(m.Id)
            }).ToList();

            return new ModelListResponse
            {
                Object = "list",
                Data = models
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to list models from OpenAI");
            return new ModelListResponse();
        }
    }

    private List<string> InferCapabilities(string modelId)
    {
        var capabilities = new List<string> { "chat" };

        if (modelId.Contains("gpt-4"))
        {
            capabilities.Add("vision");
            capabilities.Add("function-calling");
        }

        if (modelId.Contains("gpt-4o") || modelId.Contains("gpt-4-turbo"))
        {
            capabilities.Add("json-mode");
        }

        return capabilities;
    }

    private class OpenAIModelsResponse
    {
        [JsonPropertyName("object")]
        public string? Object { get; set; }

        [JsonPropertyName("data")]
        public List<OpenAIModel>? Data { get; set; }
    }

    private class OpenAIModel
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("object")]
        public string Object { get; set; } = "model";

        [JsonPropertyName("created")]
        public long? Created { get; set; }

        [JsonPropertyName("owned_by")]
        public string OwnedBy { get; set; } = string.Empty;
    }
}
