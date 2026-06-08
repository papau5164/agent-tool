using Microsoft.Extensions.AI;
using AgentTool.Core.Models;
using AgentTool.Core.Configuration;

namespace AgentTool.Api.Llm;

/// <summary>
/// Factory for creating IChatClient instances based on provider configuration
/// </summary>
public class ChatClientFactory
{
    private readonly ILogger<ChatClientFactory> _logger;
    private readonly IHttpClientFactory _httpClientFactory;

    public ChatClientFactory(ILogger<ChatClientFactory> logger, IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>
    /// Create an IChatClient for the specified provider
    /// </summary>
    public IChatClient CreateClient(LlmProvider provider)
    {
        if (!provider.IsEnabled)
            throw new InvalidOperationException($"Provider {provider.Name} is disabled");

        return provider.Type switch
        {
            LlmProviderType.OpenAI => CreateOpenAICompatibleClient(provider),
            LlmProviderType.Anthropic => CreateOpenAICompatibleClient(provider),
            LlmProviderType.Ollama => CreateOpenAICompatibleClient(provider),
            LlmProviderType.Gemini => CreateOpenAICompatibleClient(provider),
            LlmProviderType.AzureOpenAI => CreateOpenAICompatibleClient(provider),
            LlmProviderType.Custom => CreateOpenAICompatibleClient(provider),
            _ => throw new NotSupportedException($"Provider type {provider.Type} is not supported")
        };
    }

    /// <summary>
    /// Create an OpenAI-compatible client (works for most providers)
    /// </summary>
    private IChatClient CreateOpenAICompatibleClient(LlmProvider provider)
    {
        _logger.LogInformation("Creating OpenAI-compatible client for provider {ProviderName} at {Endpoint}", 
            provider.Name, provider.Endpoint);
        
        // Use OpenAI SDK with custom endpoint for compatibility
        var httpClient = _httpClientFactory.CreateClient(provider.Name);
        
        if (!string.IsNullOrEmpty(provider.ApiKey))
        {
            httpClient.DefaultRequestHeaders.Authorization = 
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", provider.ApiKey);
        }

        // For now, return a placeholder client
        // TODO: Implement proper OpenAI client integration
        throw new NotImplementedException(
            $"Provider {provider.Name} integration not yet implemented. " +
            "Please configure a custom adapter or wait for the next update.");
    }
}
