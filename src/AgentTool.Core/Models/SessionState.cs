namespace AgentTool.Core.Models;

/// <summary>
/// Represents the state of a conversation session
/// </summary>
public class SessionState
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    
    /// <summary>
    /// User ID who owns this session
    /// </summary>
    public string UserId { get; set; } = string.Empty;
    
    /// <summary>
    /// Session title (auto-generated or user-defined)
    /// </summary>
    public string Title { get; set; } = "New Conversation";
    
    /// <summary>
    /// Current state of the session
    /// </summary>
    public SessionStatus Status { get; set; } = SessionStatus.Idle;
    
    /// <summary>
    /// Conversation messages
    /// </summary>
    public List<LlmMessage> Messages { get; set; } = new();
    
    /// <summary>
    /// Active skill ID (if any)
    /// </summary>
    public string? ActiveSkillId { get; set; }
    
    /// <summary>
    /// Session metadata
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();
    
    /// <summary>
    /// Total token usage for this session
    /// </summary>
    public TokenUsage TotalTokenUsage { get; set; } = new();
    
    /// <summary>
    /// When the session was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// When the session was last updated
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// When the session expires (for hot cache)
    /// </summary>
    public DateTime? ExpiresAt { get; set; }
}

/// <summary>
/// Session status enumeration
/// </summary>
public enum SessionStatus
{
    Idle,
    Running,
    WaitingForTool,
    WaitingForHuman,
    Completed,
    Error
}
