namespace AgentTool.Core.Configuration;

/// <summary>
/// Valkey (Redis) cache configuration
/// </summary>
public class ValkeySettings
{
    /// <summary>
    /// Connection string for Valkey
    /// </summary>
    public string Connection { get; set; } = "localhost:6379";
    
    /// <summary>
    /// Default TTL for session cache in minutes
    /// </summary>
    public int SessionTtlMinutes { get; set; } = 60;
    
    /// <summary>
    /// Whether to enable caching
    /// </summary>
    public bool Enabled { get; set; } = true;
    
    /// <summary>
    /// Key prefix for all cache entries
    /// </summary>
    public string KeyPrefix { get; set; } = "agenttool:";
}
