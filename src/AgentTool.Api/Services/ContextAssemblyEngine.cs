using System.Text.Json;
using AgentTool.Api.Data;
using AgentTool.Core.Configuration;
using AgentTool.Core.Models;
using AgentTool.Core.Services;
using Microsoft.Extensions.Options;

namespace AgentTool.Api.Services;

/// <summary>
/// Service for assembling context for LLM requests
/// </summary>
public class ContextAssemblyEngine
{
    private readonly ChatMemorySettings _memorySettings;
    private readonly ILogger<ContextAssemblyEngine> _logger;

    public ContextAssemblyEngine(
        IOptions<ChatMemorySettings> memorySettings,
        ILogger<ContextAssemblyEngine> logger)
    {
        _memorySettings = memorySettings.Value;
        _logger = logger;
    }

    /// <summary>
    /// Assemble context for an LLM request
    /// </summary>
    public async Task<AssembledContext> AssembleContextAsync(
        SessionEntity session,
        string? systemPrompt = null,
        string? retrievedMemory = null)
    {
        var messages = session.Messages.OrderBy(m => m.Timestamp).ToList();
        
        _logger.LogDebug("Assembling context for session {SessionId} with {MessageCount} messages", 
            session.Id, messages.Count);

        // Calculate token budget
        var totalTokens = TokenEstimator.EstimateTokens(messages.Select(m => new LlmMessage
        {
            Role = m.Role,
            Content = m.Content
        }).ToList());

        _logger.LogDebug("Total tokens in session: {TotalTokens}, budget: {Budget}", 
            totalTokens, _memorySettings.MaxTokens);

        // Apply compaction if needed
        var compactedMessages = await ApplyCompactionAsync(messages, totalTokens);

        // Build final context
        var context = new AssembledContext
        {
            SessionId = session.Id,
            SystemPrompt = systemPrompt,
            Messages = compactedMessages,
            RetrievedMemory = retrievedMemory,
            TotalTokens = TokenEstimator.EstimateTokens(compactedMessages.Select(m => new LlmMessage
            {
                Role = m.Role,
                Content = m.Content
            }).ToList())
        };

        _logger.LogDebug("Assembled context with {MessageCount} messages and {TotalTokens} tokens", 
            context.Messages.Count, context.TotalTokens);

        return context;
    }

    /// <summary>
    /// Apply compaction strategy to messages
    /// </summary>
    private async Task<List<MessageEntity>> ApplyCompactionAsync(
        List<MessageEntity> messages,
        int totalTokens)
    {
        if (!_memorySettings.EnableCompaction)
        {
            _logger.LogDebug("Compaction disabled, returning all messages");
            return messages;
        }

        var threshold = (int)(_memorySettings.MaxTokens * _memorySettings.CompactionThreshold);
        
        if (totalTokens <= threshold)
        {
            _logger.LogDebug("Token count {TotalTokens} below threshold {Threshold}, no compaction needed", 
                totalTokens, threshold);
            return messages;
        }

        _logger.LogInformation("Token count {TotalTokens} exceeds threshold {Threshold}, applying compaction", 
            totalTokens, threshold);

        return _memorySettings.Strategy switch
        {
            CompactionStrategy.SlidingWindow => ApplySlidingWindow(messages),
            CompactionStrategy.Summarization => await ApplySummarization(messages),
            CompactionStrategy.TokenTruncation => ApplyTokenTruncation(messages),
            CompactionStrategy.Hybrid => await ApplyHybrid(messages),
            _ => messages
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
    /// Summarize older messages
    /// </summary>
    private async Task<List<MessageEntity>> ApplySummarization(List<MessageEntity> messages)
    {
        // For now, just use sliding window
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
/// Assembled context for LLM request
/// </summary>
public class AssembledContext
{
    public string SessionId { get; set; } = string.Empty;
    public string? SystemPrompt { get; set; }
    public List<MessageEntity> Messages { get; set; } = new();
    public string? RetrievedMemory { get; set; }
    public int TotalTokens { get; set; }
}
