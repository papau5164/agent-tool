namespace AgentTool.Core.Configuration;

/// <summary>
/// JWT authentication configuration
/// </summary>
public class JwtSettings
{
    /// <summary>
    /// Secret key for signing tokens (min 32 chars)
    /// </summary>
    public string SecretKey { get; set; } = string.Empty;
    
    /// <summary>
    /// Token issuer
    /// </summary>
    public string Issuer { get; set; } = "AgentTool";
    
    /// <summary>
    /// Token audience
    /// </summary>
    public string Audience { get; set; } = "AgentToolUsers";
    
    /// <summary>
    /// Access token expiration in minutes
    /// </summary>
    public int AccessTokenExpirationMinutes { get; set; } = 60;
    
    /// <summary>
    /// Refresh token expiration in days
    /// </summary>
    public int RefreshTokenExpirationDays { get; set; } = 7;
    
    /// <summary>
    /// Whether to validate issuer
    /// </summary>
    public bool ValidateIssuer { get; set; } = true;
    
    /// <summary>
    /// Whether to validate audience
    /// </summary>
    public bool ValidateAudience { get; set; } = true;
    
    /// <summary>
    /// Whether to validate lifetime
    /// </summary>
    public bool ValidateLifetime { get; set; } = true;
}
