namespace AgentTool.Core.Configuration;

/// <summary>
/// Qdrant vector database configuration
/// </summary>
public class QdrantSettings
{
    /// <summary>
    /// Qdrant host
    /// </summary>
    public string Host { get; set; } = "localhost";
    
    /// <summary>
    /// Qdrant gRPC port
    /// </summary>
    public int Port { get; set; } = 6334;
    
    /// <summary>
    /// Qdrant HTTP port
    /// </summary>
    public int HttpPort { get; set; } = 6333;
    
    /// <summary>
    /// Whether to use HTTPS
    /// </summary>
    public bool UseHttps { get; set; } = false;
    
    /// <summary>
    /// API key for authentication (if required)
    /// </summary>
    public string? ApiKey { get; set; }
    
    /// <summary>
    /// Default collection name for memories
    /// </summary>
    public string DefaultCollection { get; set; } = "memories";
    
    /// <summary>
    /// Vector dimensions
    /// </summary>
    public int VectorDimensions { get; set; } = 1536;
}
