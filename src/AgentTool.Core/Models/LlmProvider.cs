namespace AgentTool.Core.Models;

/// <summary>
/// Represents an LLM provider configuration
/// </summary>
public class LlmProvider
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    
    /// <summary>
    /// Provider name (e.g., "openai", "anthropic", "ollama")
    /// </summary>
    public string Name { get; set; } = string.Empty;
    
    /// <summary>
    /// Provider type (openai, anthropic, gemini, ollama, custom)
    /// </summary>
    public LlmProviderType Type { get; set; }
    
    /// <summary>
    /// API endpoint URL
    /// </summary>
    public string Endpoint { get; set; } = string.Empty;
    
    /// <summary>
    /// API key (encrypted)
    /// </summary>
    public string? ApiKey { get; set; }
    
    /// <summary>
    /// Default model to use
    /// </summary>
    public string DefaultModel { get; set; } = string.Empty;
    
    /// <summary>
    /// Whether this provider is enabled
    /// </summary>
    public bool IsEnabled { get; set; } = true;
    
    /// <summary>
    /// Whether this is the system default provider
    /// </summary>
    public bool IsDefault { get; set; } = false;
    
    /// <summary>
    /// Provider-specific configuration (JSON string)
    /// </summary>
    public string Config { get; set; } = "{}";
    
    /// <summary>
    /// When the provider was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// When the provider was last updated
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// LLM provider type enumeration
/// </summary>
public enum LlmProviderType
{
    OpenAI,
    Anthropic,
    Gemini,
    Ollama,
    AzureOpenAI,
    Custom
}
