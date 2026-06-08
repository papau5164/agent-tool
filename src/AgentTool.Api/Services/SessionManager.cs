using Microsoft.EntityFrameworkCore;
using AgentTool.Api.Data;
using AgentTool.Core.Models;

namespace AgentTool.Api.Services;

/// <summary>
/// Service for managing conversation sessions
/// </summary>
public class SessionManager
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<SessionManager> _logger;

    public SessionManager(AppDbContext dbContext, ILogger<SessionManager> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    /// <summary>
    /// Create a new session
    /// </summary>
    public async Task<SessionEntity> CreateSessionAsync(string userId, string? title = null)
    {
        var session = new SessionEntity
        {
            Id = Guid.NewGuid().ToString(),
            UserId = userId,
            Title = title ?? "New Conversation",
            Status = SessionStatus.Idle,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Metadata = "{}",
            TotalTokenUsage = "{}"
        };

        _dbContext.Sessions.Add(session);
        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Created session {SessionId} for user {UserId}", session.Id, userId);

        return session;
    }

    /// <summary>
    /// Get a session by ID
    /// </summary>
    public async Task<SessionEntity?> GetSessionAsync(string sessionId)
    {
        return await _dbContext.Sessions
            .Include(s => s.Messages)
            .FirstOrDefaultAsync(s => s.Id == sessionId);
    }

    /// <summary>
    /// Get all sessions for a user
    /// </summary>
    public async Task<List<SessionEntity>> GetUserSessionsAsync(string userId, int skip = 0, int take = 50)
    {
        return await _dbContext.Sessions
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.UpdatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync();
    }

    /// <summary>
    /// Update session status
    /// </summary>
    public async Task UpdateSessionStatusAsync(string sessionId, SessionStatus status)
    {
        var session = await _dbContext.Sessions.FindAsync(sessionId);
        if (session == null)
        {
            _logger.LogWarning("Session {SessionId} not found", sessionId);
            return;
        }

        session.Status = status;
        session.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        _logger.LogDebug("Updated session {SessionId} status to {Status}", sessionId, status);
    }

    /// <summary>
    /// Add a message to a session
    /// </summary>
    public async Task<MessageEntity> AddMessageAsync(
        string sessionId,
        MessageRole role,
        string content,
        string? metadata = null,
        string? tokenUsage = null)
    {
        var message = new MessageEntity
        {
            Id = Guid.NewGuid().ToString(),
            SessionId = sessionId,
            Role = role,
            Content = content,
            Timestamp = DateTime.UtcNow,
            Metadata = metadata,
            TokenUsage = tokenUsage
        };

        _dbContext.Messages.Add(message);

        // Update session timestamp
        var session = await _dbContext.Sessions.FindAsync(sessionId);
        if (session != null)
        {
            session.UpdatedAt = DateTime.UtcNow;
        }

        await _dbContext.SaveChangesAsync();

        _logger.LogDebug("Added {Role} message to session {SessionId}", role, sessionId);

        return message;
    }

    /// <summary>
    /// Get all messages for a session
    /// </summary>
    public async Task<List<MessageEntity>> GetSessionMessagesAsync(string sessionId)
    {
        return await _dbContext.Messages
            .Where(m => m.SessionId == sessionId)
            .OrderBy(m => m.Timestamp)
            .ToListAsync();
    }

    /// <summary>
    /// Delete a session and all its messages
    /// </summary>
    public async Task DeleteSessionAsync(string sessionId)
    {
        var session = await _dbContext.Sessions
            .Include(s => s.Messages)
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null)
        {
            _logger.LogWarning("Session {SessionId} not found for deletion", sessionId);
            return;
        }

        _dbContext.Sessions.Remove(session);
        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Deleted session {SessionId}", sessionId);
    }

    /// <summary>
    /// Update session title
    /// </summary>
    public async Task UpdateSessionTitleAsync(string sessionId, string title)
    {
        var session = await _dbContext.Sessions.FindAsync(sessionId);
        if (session == null)
        {
            _logger.LogWarning("Session {SessionId} not found", sessionId);
            return;
        }

        session.Title = title;
        session.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        _logger.LogDebug("Updated session {SessionId} title to {Title}", sessionId, title);
    }

    /// <summary>
    /// Update session metadata
    /// </summary>
    public async Task UpdateSessionMetadataAsync(string sessionId, string metadata)
    {
        var session = await _dbContext.Sessions.FindAsync(sessionId);
        if (session == null)
        {
            _logger.LogWarning("Session {SessionId} not found", sessionId);
            return;
        }

        session.Metadata = metadata;
        session.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();
    }

    /// <summary>
    /// Update session token usage
    /// </summary>
    public async Task UpdateSessionTokenUsageAsync(string sessionId, string tokenUsage)
    {
        var session = await _dbContext.Sessions.FindAsync(sessionId);
        if (session == null)
        {
            _logger.LogWarning("Session {SessionId} not found", sessionId);
            return;
        }

        session.TotalTokenUsage = tokenUsage;
        session.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();
    }

    /// <summary>
    /// Set active skill for a session
    /// </summary>
    public async Task SetActiveSkillAsync(string sessionId, string? skillId)
    {
        var session = await _dbContext.Sessions.FindAsync(sessionId);
        if (session == null)
        {
            _logger.LogWarning("Session {SessionId} not found", sessionId);
            return;
        }

        session.ActiveSkillId = skillId;
        session.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        _logger.LogDebug("Set active skill for session {SessionId} to {SkillId}", sessionId, skillId);
    }
}
