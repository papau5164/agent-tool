namespace AgentTool.Api.Llm;

/// <summary>
/// Interface for discovering available models from LLM providers
/// </summary>
public interface IModelDiscoveryProvider
{
    /// <summary>
    /// Provider name
    /// </summary>
    string ProviderName { get; }
    
    /// <summary>
    /// Whether this provider supports model listing
    /// </summary>
    bool SupportsModelListing { get; }
    
    /// <summary>
    /// List available models from this provider
    /// </summary>
    Task<ModelListResponse> ListModelsAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Response containing list of available models
/// </summary>
public class ModelListResponse
{
    public string Object { get; set; } = "list";
    public List<ModelInfo> Data { get; set; } = new();
}

/// <summary>
/// Information about a single model
/// </summary>
public class ModelInfo
{
    /// <summary>
    /// Model identifier
    /// </summary>
    public string Id { get; set; } = string.Empty;
    
    /// <summary>
    /// Display name
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;
    
    /// <summary>
    /// Model object type
    /// </summary>
    public string Object { get; set; } = "model";
    
    /// <summary>
    /// Creation timestamp (Unix)
    /// </summary>
    public long? Created { get; set; }
    
    /// <summary>
    /// Provider/owner
    /// </summary>
    public string OwnedBy { get; set; } = string.Empty;
    
    /// <summary>
    /// Maximum input tokens (context window)
    /// </summary>
    public int? MaxInputTokens { get; set; }
    
    /// <summary>
    /// Maximum output tokens
    /// </summary>
    public int? MaxOutputTokens { get; set; }
    
    /// <summary>
    /// Model capabilities
    /// </summary>
    public List<string> Capabilities { get; set; } = new();
    
    /// <summary>
    /// Model status (for local providers)
    /// </summary>
    public ModelStatus? Status { get; set; }
    
    /// <summary>
    /// Pricing information
    /// </summary>
    public PricingInfo? Pricing { get; set; }
}

/// <summary>
/// Model status enumeration
/// </summary>
public enum ModelStatus
{
    Unknown,
    Loaded,
    Unloaded,
    Loading,
    Failed
}

/// <summary>
/// Pricing information for a model
/// </summary>
public class PricingInfo
{
    /// <summary>
    /// Price per 1M input tokens (in USD)
    /// </summary>
    public decimal? InputPerMillion { get; set; }
    
    /// <summary>
    /// Price per 1M output tokens (in USD)
    /// </summary>
    public decimal? OutputPerMillion { get; set; }
    
    /// <summary>
    /// Price per 1M cached input tokens (in USD)
    /// </summary>
    public decimal? CachedInputPerMillion { get; set; }
}
