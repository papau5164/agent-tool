using Microsoft.Extensions.AI;
using AgentTool.Core.Models;

namespace AgentTool.Api.Llm;

/// <summary>
/// Service for managing multiple LLM providers and routing requests
/// </summary>
public class LlmProviderService
{
    private readonly ChatClientFactory _factory;
    private readonly Dictionary<string, LlmProvider> _providers = new();
    private readonly Dictionary<string, IChatClient> _clients = new();
    private readonly ILogger<LlmProviderService> _logger;

    public LlmProviderService(ChatClientFactory factory, ILogger<LlmProviderService> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    /// <summary>
    /// Register a provider configuration
    /// </summary>
    public void RegisterProvider(LlmProvider provider)
    {
        _providers[provider.Id] = provider;
        
        // Create client if enabled
        if (provider.IsEnabled)
        {
            try
            {
                _clients[provider.Id] = _factory.CreateClient(provider);
                _logger.LogInformation("Registered provider {ProviderName} ({ProviderId})", 
                    provider.Name, provider.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create client for provider {ProviderName}", 
                    provider.Name);
            }
        }
    }

    /// <summary>
    /// Get a chat client for the specified provider
    /// </summary>
    public IChatClient GetClient(string providerId)
    {
        if (!_clients.TryGetValue(providerId, out var client))
            throw new KeyNotFoundException($"Provider {providerId} not found or not enabled");
        
        return client;
    }

    /// <summary>
    /// Get the default provider
    /// </summary>
    public LlmProvider GetDefaultProvider()
    {
        var defaultProvider = _providers.Values.FirstOrDefault(p => p.IsDefault && p.IsEnabled);
        
        if (defaultProvider == null)
            defaultProvider = _providers.Values.FirstOrDefault(p => p.IsEnabled);
        
        if (defaultProvider == null)
            throw new InvalidOperationException("No enabled providers available");
        
        return defaultProvider;
    }

    /// <summary>
    /// Get all registered providers
    /// </summary>
    public IReadOnlyList<LlmProvider> GetAllProviders()
    {
        return _providers.Values.ToList();
    }

    /// <summary>
    /// Get all enabled providers
    /// </summary>
    public IReadOnlyList<LlmProvider> GetEnabledProviders()
    {
        return _providers.Values.Where(p => p.IsEnabled).ToList();
    }

    /// <summary>
    /// Send a chat completion request
    /// </summary>
    public async Task<ChatCompletion> CompleteAsync(
        string providerId,
        IList<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var client = GetClient(providerId);
        return await client.CompleteAsync(messages, options, cancellationToken);
    }

    /// <summary>
    /// Send a streaming chat completion request
    /// </summary>
    public IAsyncEnumerable<StreamingChatCompletionUpdate> CompleteStreamingAsync(
        string providerId,
        IList<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var client = GetClient(providerId);
        return client.CompleteStreamingAsync(messages, options, cancellationToken);
    }

    /// <summary>
    /// Update provider configuration
    /// </summary>
    public void UpdateProvider(LlmProvider provider)
    {
        _providers[provider.Id] = provider;
        
        // Recreate client if enabled
        if (provider.IsEnabled)
        {
            try
            {
                _clients[provider.Id] = _factory.CreateClient(provider);
                _logger.LogInformation("Updated provider {ProviderName}", provider.Name);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update client for provider {ProviderName}", 
                    provider.Name);
                _clients.Remove(provider.Id);
            }
        }
        else
        {
            _clients.Remove(provider.Id);
        }
    }

    /// <summary>
    /// Remove a provider
    /// </summary>
    public void RemoveProvider(string providerId)
    {
        _providers.Remove(providerId);
        _clients.Remove(providerId);
        _logger.LogInformation("Removed provider {ProviderId}", providerId);
    }
}
