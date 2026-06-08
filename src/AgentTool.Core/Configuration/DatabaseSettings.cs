namespace AgentTool.Core.Configuration;

/// <summary>
/// Database configuration settings
/// </summary>
public class DatabaseSettings
{
    /// <summary>
    /// Database provider type
    /// </summary>
    public DatabaseProvider Provider { get; set; } = DatabaseProvider.PostgreSQL;
    
    /// <summary>
    /// Connection string
    /// </summary>
    public string ConnectionString { get; set; } = string.Empty;
    
    /// <summary>
    /// Whether to enable vector search extension
    /// </summary>
    public bool EnableVectorSearch { get; set; } = true;
    
    /// <summary>
    /// Vector dimensions for embeddings
    /// </summary>
    public int VectorDimensions { get; set; } = 1536;
}

/// <summary>
/// Database provider enumeration
/// </summary>
public enum DatabaseProvider
{
    PostgreSQL,
    SqlServer,
    MySql,
    Oracle,
    SQLite
}
