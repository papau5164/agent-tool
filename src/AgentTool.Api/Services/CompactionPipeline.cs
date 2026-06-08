using AgentTool.Api.Data;
using AgentTool.Core.Configuration;
using AgentTool.Core.Models;
using AgentTool.Core.Services;
using Microsoft.Extensions.Options;

namespace AgentTool.Api.Services;

/// <summary>
/// Service for compacting conversation history
/// </summary>
public class CompactionPipeline
{
    private readonly ChatMemorySettings _memorySettings;
    private readonly ILogger<CompactionPipeline> _logger;

    public CompactionPipeline(
        IOptions<ChatMemorySettings> memorySettings,
        ILogger<CompactionPipeline> logger)
    {
        _memorySettings = memorySettings.Value;
        _logger = logger;
    }

    /// <summary>
    /// Compact conversation history
    /// </summary>
    public async Task<CompactionResult> CompactAsync(
        List<MessageEntity> messages,
        int currentTokens)
    {
        if (!_memorySettings.EnableCompaction)
        {
            return new CompactionResult
            {
                Messages = messages,
                OriginalTokens = currentTokens,
                CompactedTokens = currentTokens,
                WasCompacted = false
            };
        }

        var threshold = (int)(_memorySettings.MaxTokens * _memorySettings.CompactionThreshold);
        
        if (currentTokens <= threshold)
        {
            _logger.LogDebug("No compaction needed: {CurrentTokens} <= {Threshold}", 
                currentTokens, threshold);
            
            return new CompactionResult
            {
                Messages = messages,
                OriginalTokens = currentTokens,
                CompactedTokens = currentTokens,
                WasCompacted = false
            };
        }

        _logger.LogInformation("Compaction needed: {CurrentTokens} > {Threshold}", 
            currentTokens, threshold);

        var compactedMessages = _memorySettings.Strategy switch
        {
            CompactionStrategy.SlidingWindow => ApplySlidingWindow(messages),
            CompactionStrategy.Summarization => await ApplySummarization(messages),
            CompactionStrategy.TokenTruncation => ApplyTokenTruncation(messages),
            CompactionStrategy.Hybrid => await ApplyHybrid(messages),
            _ => messages
        };

        var compactedTokens = TokenEstimator.EstimateTokens(compactedMessages.Select(m => new LlmMessage
        {
            Role = m.Role,
            Content = m.Content
        }).ToList());

        _logger.LogInformation("Compaction complete: {OriginalTokens} -> {CompactedTokens} tokens", 
            currentTokens, compactedTokens);

        return new CompactionResult
        {
            Messages = compactedMessages,
            OriginalTokens = currentTokens,
            CompactedTokens = compactedTokens,
            WasCompacted = true,
            Strategy = _memorySettings.Strategy.ToString()
        };
    }

    /// <summary>
    /// Keep only the most recent N messages
    /// </summary>
    private List<MessageEntity> ApplySlidingWindow(List<MessageEntity> messages)
    {
        var keepCount = Math.Min(_memorySettings.KeepRecentMessages, messages.Count);
        var result = messages.TakeLast(keepCount).ToList();
        
        _logger.LogDebug("Sliding window: keeping {KeepCount} of {TotalCount} messages", 
            keepCount, messages.Count);
        
        return result;
    }

    /// <summary>
    /// Summarize older messages (placeholder - requires LLM)
    /// </summary>
    private async Task<List<MessageEntity>> ApplySummarization(List<MessageEntity> messages)
    {
        // TODO: Implement actual summarization with LLM
        _logger.LogWarning("Summarization not yet implemented, falling back to sliding window");
        return ApplySlidingWindow(messages);
    }

    /// <summary>
    /// Truncate based on token count
    /// </summary>
    private List<MessageEntity> ApplyTokenTruncation(List<MessageEntity> messages)
    {
        var result = new List<MessageEntity>();
        var currentTokens = 0;

        // Always keep the most recent messages
        var recentMessages = messages.TakeLast(_memorySettings.KeepRecentMessages).ToList();
        
        // Add older messages from most recent to oldest until we hit the budget
        for (int i = messages.Count - _memorySettings.KeepRecentMessages - 1; i >= 0; i--)
        {
            var msg = messages[i];
            var msgTokens = TokenEstimator.EstimateTokens(msg.Content) + 4; // +4 for overhead

            if (currentTokens + msgTokens > _memorySettings.MaxTokens)
                break;

            result.Insert(0, msg);
            currentTokens += msgTokens;
        }

        // Add recent messages
        result.AddRange(recentMessages);

        _logger.LogDebug("Token truncation: keeping {KeepCount} of {TotalCount} messages ({Tokens} tokens)", 
            result.Count, messages.Count, currentTokens);

        return result;
    }

    /// <summary>
    /// Combine multiple strategies
    /// </summary>
    private async Task<List<MessageEntity>> ApplyHybrid(List<MessageEntity> messages)
    {
        // First try token truncation
        var result = ApplyTokenTruncation(messages);
        
        // If still too many tokens, apply sliding window
        var tokens = TokenEstimator.EstimateTokens(result.Select(m => new LlmMessage
        {
            Role = m.Role,
            Content = m.Content
        }).ToList());

        if (tokens > _memorySettings.MaxTokens)
        {
            _logger.LogDebug("Hybrid: token truncation insufficient, applying sliding window");
            result = ApplySlidingWindow(result);
        }

        return result;
    }
}

/// <summary>
/// Result of compaction operation
/// </summary>
public class CompactionResult
{
    public List<MessageEntity> Messages { get; set; } = new();
    public int OriginalTokens { get; set; }
    public int CompactedTokens { get; set; }
    public bool WasCompacted { get; set; }
    public string? Strategy { get; set; }
    public double CompressionRatio => OriginalTokens > 0 
        ? (double)CompactedTokens / OriginalTokens 
        : 1.0;
}
