using AgentTool.Core.Models;

namespace AgentTool.Api.Llm;

/// <summary>
/// Service for discovering models from all registered providers
/// </summary>
public class ModelDiscoveryService
{
    private readonly Dictionary<string, IModelDiscoveryProvider> _providers = new();
    private readonly Dictionary<string, ModelListResponse> _cache = new();
    private readonly Dictionary<string, DateTime> _cacheTimestamps = new();
    private readonly ILogger<ModelDiscoveryService> _logger;

    public ModelDiscoveryService(ILogger<ModelDiscoveryService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Register a model discovery provider
    /// </summary>
    public void RegisterProvider(IModelDiscoveryProvider provider)
    {
        _providers[provider.ProviderName] = provider;
        _logger.LogInformation("Registered model discovery provider: {ProviderName}", 
            provider.ProviderName);
    }

    /// <summary>
    /// List models from a specific provider
    /// </summary>
    public async Task<ModelListResponse> ListModelsAsync(
        string providerName,
        bool forceRefresh = false,
        CancellationToken cancellationToken = default)
    {
        if (!_providers.TryGetValue(providerName, out var provider))
            throw new KeyNotFoundException($"Provider {providerName} not registered");

        if (!provider.SupportsModelListing)
            return new ModelListResponse();

        // Check cache (5 minutes for cloud providers, 30 seconds for local)
        var cacheDuration = IsLocalProvider(providerName) ? TimeSpan.FromSeconds(30) : TimeSpan.FromMinutes(5);
        
        if (!forceRefresh && 
            _cache.TryGetValue(providerName, out var cached) &&
            _cacheTimestamps.TryGetValue(providerName, out var timestamp) &&
            DateTime.UtcNow - timestamp < cacheDuration)
        {
            return cached;
        }

        // Fetch from provider
        var response = await provider.ListModelsAsync(cancellationToken);
        
        // Update cache
        _cache[providerName] = response;
        _cacheTimestamps[providerName] = DateTime.UtcNow;

        return response;
    }

    /// <summary>
    /// List models from all registered providers
    /// </summary>
    public async Task<Dictionary<string, ModelListResponse>> ListAllModelsAsync(
        bool forceRefresh = false,
        CancellationToken cancellationToken = default)
    {
        var results = new Dictionary<string, ModelListResponse>();

        foreach (var providerName in _providers.Keys)
        {
            try
            {
                var models = await ListModelsAsync(providerName, forceRefresh, cancellationToken);
                results[providerName] = models;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to list models from provider {ProviderName}", 
                    providerName);
                results[providerName] = new ModelListResponse();
            }
        }

        return results;
    }

    /// <summary>
    /// Get a specific model by ID from any provider
    /// </summary>
    public async Task<ModelInfo?> GetModelAsync(
        string modelId,
        CancellationToken cancellationToken = default)
    {
        var allModels = await ListAllModelsAsync(cancellationToken: cancellationToken);

        foreach (var (_, response) in allModels)
        {
            var model = response.Data.FirstOrDefault(m => m.Id == modelId);
            if (model != null)
                return model;
        }

        return null;
    }

    /// <summary>
    /// Get all registered provider names
    /// </summary>
    public IReadOnlyList<string> GetProviderNames()
    {
        return _providers.Keys.ToList();
    }

    private bool IsLocalProvider(string providerName)
    {
        return providerName.ToLower() switch
        {
            "ollama" => true,
            "llama.cpp" => true,
            "vllm" => true,
            _ => false
        };
    }
}
