namespace AgentTool.Core.Configuration;

/// <summary>
/// LLM provider configuration settings
/// </summary>
public class LlmProviderSettings
{
    /// <summary>
    /// Default provider ID to use
    /// </summary>
    public string DefaultProviderId { get; set; } = string.Empty;
    
    /// <summary>
    /// Default model for planning tasks (complex reasoning)
    /// </summary>
    public string PlanningModel { get; set; } = "gpt-4o";
    
    /// <summary>
    /// Default model for execution tasks (fast, cheap)
    /// </summary>
    public string ExecutionModel { get; set; } = "gpt-4o-mini";
    
    /// <summary>
    /// Request timeout in seconds
    /// </summary>
    public int RequestTimeoutSeconds { get; set; } = 120;
    
    /// <summary>
    /// Maximum retries for failed requests
    /// </summary>
    public int MaxRetries { get; set; } = 3;
    
    /// <summary>
    /// Whether to enable streaming responses
    /// </summary>
    public bool EnableStreaming { get; set; } = true;
    
    /// <summary>
    /// Temperature for generation (0.0 - 2.0)
    /// </summary>
    public double Temperature { get; set; } = 0.7;
    
    /// <summary>
    /// Maximum tokens to generate in a single response
    /// </summary>
    public int MaxTokensToGenerate { get; set; } = 4000;
}
