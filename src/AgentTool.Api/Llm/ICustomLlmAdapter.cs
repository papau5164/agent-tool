namespace AgentTool.Api.Llm;

/// <summary>
/// Interface for custom LLM adapters.
/// Implement this interface to integrate any custom LLM API.
/// </summary>
public interface ICustomLlmAdapter
{
    /// <summary>
    /// Adapter name
    /// </summary>
    string Name { get; }
    
    /// <summary>
    /// Complete a chat request
    /// </summary>
    Task<CustomChatResponse> CompleteAsync(
        CustomChatRequest request,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Stream a chat response
    /// </summary>
    IAsyncEnumerable<CustomChatStreamChunk> StreamAsync(
        CustomChatRequest request,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get embedding for text
    /// </summary>
    Task<float[]> GetEmbeddingAsync(
        string text,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// List available models
    /// </summary>
    Task<IReadOnlyList<CustomModelInfo>> ListModelsAsync(
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Custom chat request
/// </summary>
public class CustomChatRequest
{
    /// <summary>
    /// Model identifier
    /// </summary>
    public string Model { get; set; } = string.Empty;
    
    /// <summary>
    /// Conversation messages
    /// </summary>
    public List<CustomChatMessage> Messages { get; set; } = new();
    
    /// <summary>
    /// Temperature (0.0 - 2.0)
    /// </summary>
    public double? Temperature { get; set; }
    
    /// <summary>
    /// Maximum tokens to generate
    /// </summary>
    public int? MaxTokens { get; set; }
    
    /// <summary>
    /// Whether to stream the response
    /// </summary>
    public bool Stream { get; set; } = false;
    
    /// <summary>
    /// Additional parameters
    /// </summary>
    public Dictionary<string, object>? Parameters { get; set; }
}

/// <summary>
/// Custom chat message
/// </summary>
public class CustomChatMessage
{
    /// <summary>
    /// Message role (system, user, assistant)
    /// </summary>
    public string Role { get; set; } = string.Empty;
    
    /// <summary>
    /// Message content
    /// </summary>
    public string Content { get; set; } = string.Empty;
}

/// <summary>
/// Custom chat response
/// </summary>
public class CustomChatResponse
{
    /// <summary>
    /// Response content
    /// </summary>
    public string Content { get; set; } = string.Empty;
    
    /// <summary>
    /// Model used
    /// </summary>
    public string Model { get; set; } = string.Empty;
    
    /// <summary>
    /// Token usage
    /// </summary>
    public CustomTokenUsage? Usage { get; set; }
    
    /// <summary>
    /// Finish reason
    /// </summary>
    public string? FinishReason { get; set; }
}

/// <summary>
/// Custom chat stream chunk
/// </summary>
public class CustomChatStreamChunk
{
    /// <summary>
    /// Chunk content
    /// </summary>
    public string Content { get; set; } = string.Empty;
    
    /// <summary>
    /// Whether this is the final chunk
    /// </summary>
    public bool IsFinal { get; set; } = false;
    
    /// <summary>
    /// Token usage (only in final chunk)
    /// </summary>
    public CustomTokenUsage? Usage { get; set; }
}

/// <summary>
/// Custom token usage
/// </summary>
public class CustomTokenUsage
{
    /// <summary>
    /// Prompt tokens
    /// </summary>
    public int PromptTokens { get; set; }
    
    /// <summary>
    /// Completion tokens
    /// </summary>
    public int CompletionTokens { get; set; }
    
    /// <summary>
    /// Total tokens
    /// </summary>
    public int TotalTokens => PromptTokens + CompletionTokens;
}

/// <summary>
/// Custom model information
/// </summary>
public class CustomModelInfo
{
    /// <summary>
    /// Model identifier
    /// </summary>
    public string Id { get; set; } = string.Empty;
    
    /// <summary>
    /// Display name
    /// </summary>
    public string Name { get; set; } = string.Empty;
    
    /// <summary>
    /// Description
    /// </summary>
    public string? Description { get; set; }
    
    /// <summary>
    /// Context window size
    /// </summary>
    public int? ContextWindow { get; set; }
    
    /// <summary>
    /// Capabilities
    /// </summary>
    public List<string> Capabilities { get; set; } = new();
}
