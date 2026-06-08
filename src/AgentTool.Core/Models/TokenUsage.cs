namespace AgentTool.Core.Models;

/// <summary>
/// Tracks token usage for LLM API calls
/// </summary>
public class TokenUsage
{
    /// <summary>
    /// Number of tokens in the prompt
    /// </summary>
    public int PromptTokens { get; set; }
    
    /// <summary>
    /// Number of tokens in the completion
    /// </summary>
    public int CompletionTokens { get; set; }
    
    /// <summary>
    /// Total tokens used
    /// </summary>
    public int TotalTokens => PromptTokens + CompletionTokens;
    
    /// <summary>
    /// Estimated cost in USD (if available)
    /// </summary>
    public decimal? EstimatedCost { get; set; }
    
    /// <summary>
    /// Model used for this request
    /// </summary>
    public string? Model { get; set; }
    
    /// <summary>
    /// Provider used for this request
    /// </summary>
    public string? Provider { get; set; }
}
