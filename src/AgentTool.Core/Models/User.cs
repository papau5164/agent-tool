namespace AgentTool.Core.Models;

/// <summary>
/// Represents a user in the system
/// </summary>
public class User
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    
    /// <summary>
    /// User's email address (used for login)
    /// </summary>
    public string Email { get; set; } = string.Empty;
    
    /// <summary>
    /// Hashed password
    /// </summary>
    public string PasswordHash { get; set; } = string.Empty;
    
    /// <summary>
    /// User's display name
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;
    
    /// <summary>
    /// User's role in the system
    /// </summary>
    public UserRole Role { get; set; } = UserRole.User;
    
    /// <summary>
    /// Whether the user account is active
    /// </summary>
    public bool IsActive { get; set; } = true;
    
    /// <summary>
    /// When the user was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// When the user last logged in
    /// </summary>
    public DateTime? LastLoginAt { get; set; }
    
    /// <summary>
    /// User preferences (JSON string)
    /// </summary>
    public string Preferences { get; set; } = "{}";
}

/// <summary>
/// User role enumeration (RBAC)
/// </summary>
public enum UserRole
{
    /// <summary>
    /// Basic user - can chat and manage own sessions
    /// </summary>
    User = 0,
    
    /// <summary>
    /// Power user - can create personal skills and set LLM preferences
    /// </summary>
    PowerUser = 1,
    
    /// <summary>
    /// Admin - can manage users, global LLM providers, view logs
    /// </summary>
    Admin = 2,
    
    /// <summary>
    /// Skill developer - can manage global skills and MCP servers
    /// </summary>
    SkillDeveloper = 3,
    
    /// <summary>
    /// DevOps - can deploy, restart services, debug
    /// </summary>
    DevOps = 4
}
