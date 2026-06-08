using System.Text.Json;
using AgentTool.Api.Data;
using AgentTool.Core.Configuration;
using AgentTool.Core.Models;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace AgentTool.Api.Services;

/// <summary>
/// Service for caching sessions in Valkey (Redis-compatible)
/// </summary>
public class ValkeySessionCache
{
    private readonly IConnectionMultiplexer? _redis;
    private readonly IDatabase? _db;
    private readonly ValkeySettings _settings;
    private readonly ILogger<ValkeySessionCache> _logger;
    private readonly bool _enabled;

    public ValkeySessionCache(
        IOptions<ValkeySettings> settings,
        ILogger<ValkeySessionCache> logger)
    {
        _settings = settings.Value;
        _logger = logger;
        _enabled = _settings.Enabled;

        if (_enabled)
        {
            try
            {
                var configuration = ConfigurationOptions.Parse(_settings.Connection);
                configuration.AbortOnConnectFail = false;
                _redis = ConnectionMultiplexer.Connect(configuration);
                _db = _redis.GetDatabase();
                _logger.LogInformation("Connected to Valkey at {Connection}", _settings.Connection);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to connect to Valkey. Caching disabled.");
                _enabled = false;
            }
        }
        else
        {
            _logger.LogInformation("Valkey caching is disabled");
        }
    }

    /// <summary>
    /// Cache a session
    /// </summary>
    public async Task CacheSessionAsync(SessionEntity session)
    {
        if (!_enabled || _db == null)
            return;

        try
        {
            var key = GetSessionKey(session.Id);
            var json = JsonSerializer.Serialize(session);
            var expiry = TimeSpan.FromMinutes(_settings.SessionTtlMinutes);

            await _db.StringSetAsync(key, json, expiry);
            _logger.LogDebug("Cached session {SessionId} with TTL {Ttl} minutes", 
                session.Id, _settings.SessionTtlMinutes);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to cache session {SessionId}", session.Id);
        }
    }

    /// <summary>
    /// Get a cached session
    /// </summary>
    public async Task<SessionEntity?> GetCachedSessionAsync(string sessionId)
    {
        if (!_enabled || _db == null)
            return null;

        try
        {
            var key = GetSessionKey(sessionId);
            var json = await _db.StringGetAsync(key);

            if (json.IsNullOrEmpty)
            {
                _logger.LogDebug("Session {SessionId} not found in cache", sessionId);
                return null;
            }

            var session = JsonSerializer.Deserialize<SessionEntity>(json.ToString());
            _logger.LogDebug("Retrieved session {SessionId} from cache", sessionId);
            return session;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to retrieve session {SessionId} from cache", sessionId);
            return null;
        }
    }

    /// <summary>
    /// Remove a cached session
    /// </summary>
    public async Task RemoveCachedSessionAsync(string sessionId)
    {
        if (!_enabled || _db == null)
            return;

        try
        {
            var key = GetSessionKey(sessionId);
            await _db.KeyDeleteAsync(key);
            _logger.LogDebug("Removed session {SessionId} from cache", sessionId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to remove session {SessionId} from cache", sessionId);
        }
    }

    /// <summary>
    /// Refresh session TTL
    /// </summary>
    public async Task RefreshSessionTtlAsync(string sessionId)
    {
        if (!_enabled || _db == null)
            return;

        try
        {
            var key = GetSessionKey(sessionId);
            var expiry = TimeSpan.FromMinutes(_settings.SessionTtlMinutes);
            await _db.KeyExpireAsync(key, expiry);
            _logger.LogDebug("Refreshed TTL for session {SessionId}", sessionId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to refresh TTL for session {SessionId}", sessionId);
        }
    }

    /// <summary>
    /// Check if Valkey is connected
    /// </summary>
    public bool IsConnected => _enabled && _redis?.IsConnected == true;

    private string GetSessionKey(string sessionId)
    {
        return $"{_settings.KeyPrefix}session:{sessionId}";
    }
}
