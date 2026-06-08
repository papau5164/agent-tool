namespace AgentTool.Core.Models;

/// <summary>
/// Represents a message in an LLM conversation
/// </summary>
public class LlmMessage
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    
    /// <summary>
    /// Role of the message sender (user, assistant, system)
    /// </summary>
    public MessageRole Role { get; set; }
    
    /// <summary>
    /// Content of the message
    /// </summary>
    public string Content { get; set; } = string.Empty;
    
    /// <summary>
    /// Timestamp when the message was created
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Optional metadata (tool calls, function results, etc.)
    /// </summary>
    public Dictionary<string, object>? Metadata { get; set; }
    
    /// <summary>
    /// Token usage for this message (if available)
    /// </summary>
    public TokenUsage? TokenUsage { get; set; }
}

/// <summary>
/// Message role enumeration
/// </summary>
public enum MessageRole
{
    System,
    User,
    Assistant,
    Tool
}
