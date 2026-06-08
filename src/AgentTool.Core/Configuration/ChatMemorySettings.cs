namespace AgentTool.Core.Configuration;

/// <summary>
/// Chat memory and compaction settings
/// </summary>
public class ChatMemorySettings
{
    /// <summary>
    /// Maximum number of messages to keep in context
    /// </summary>
    public int MaxMessages { get; set; } = 50;
    
    /// <summary>
    /// Maximum token budget for conversation history
    /// </summary>
    public int MaxTokens { get; set; } = 4000;
    
    /// <summary>
    /// Whether to enable automatic compaction
    /// </summary>
    public bool EnableCompaction { get; set; } = true;
    
    /// <summary>
    /// Token threshold to trigger compaction (percentage of MaxTokens)
    /// </summary>
    public double CompactionThreshold { get; set; } = 0.8;
    
    /// <summary>
    /// Number of recent messages to always keep (never compact)
    /// </summary>
    public int KeepRecentMessages { get; set; } = 10;
    
    /// <summary>
    /// Compaction strategy to use
    /// </summary>
    public CompactionStrategy Strategy { get; set; } = CompactionStrategy.SlidingWindow;
}

/// <summary>
/// Compaction strategy enumeration
/// </summary>
public enum CompactionStrategy
{
    /// <summary>
    /// Keep the most recent N messages
    /// </summary>
    SlidingWindow,
    
    /// <summary>
    /// Summarize older messages
    /// </summary>
    Summarization,
    
    /// <summary>
    /// Use token-based truncation
    /// </summary>
    TokenTruncation,
    
    /// <summary>
    /// Combine multiple strategies
    /// </summary>
    Hybrid
}
