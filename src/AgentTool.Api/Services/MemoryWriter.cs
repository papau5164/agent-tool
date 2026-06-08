using System.Text.Json;
using AgentTool.Api.Data;
using AgentTool.Core.Configuration;
using AgentTool.Core.Models;
using Microsoft.Extensions.Options;

namespace AgentTool.Api.Services;

/// <summary>
/// Service for writing memories to Qdrant vector database
/// </summary>
public class MemoryWriter
{
    private readonly QdrantSettings _qdrantSettings;
    private readonly HttpClient _httpClient;
    private readonly ILogger<MemoryWriter> _logger;

    public MemoryWriter(
        IOptions<QdrantSettings> qdrantSettings,
        IHttpClientFactory httpClientFactory,
        ILogger<MemoryWriter> logger)
    {
        _qdrantSettings = qdrantSettings.Value;
        _httpClient = httpClientFactory.CreateClient("qdrant");
        _logger = logger;

        var baseUrl = _qdrantSettings.UseHttps ? "https" : "http";
        _httpClient.BaseAddress = new Uri($"{baseUrl}://{_qdrantSettings.Host}:{_qdrantSettings.HttpPort}");

        if (!string.IsNullOrEmpty(_qdrantSettings.ApiKey))
        {
            _httpClient.DefaultRequestHeaders.Add("api-key", _qdrantSettings.ApiKey);
        }
    }

    /// <summary>
    /// Write a memory to Qdrant
    /// </summary>
    public async Task WriteMemoryAsync(
        string sessionId,
        string userId,
        string content,
        float[] embedding,
        Dictionary<string, object>? metadata = null)
    {
        try
        {
            var pointId = Guid.NewGuid().ToString();
            var payload = new Dictionary<string, object>
            {
                ["session_id"] = sessionId,
                ["user_id"] = userId,
                ["content"] = content,
                ["timestamp"] = DateTime.UtcNow.ToString("O")
            };

            if (metadata != null)
            {
                foreach (var kvp in metadata)
                {
                    payload[kvp.Key] = kvp.Value;
                }
            }

            var point = new
            {
                id = pointId,
                vector = embedding,
                payload = payload
            };

            var request = new
            {
                points = new[] { point }
            };

            var json = JsonSerializer.Serialize(request);
            var content2 = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.PutAsync(
                $"/collections/{_qdrantSettings.DefaultCollection}/points",
                content2);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogDebug("Successfully wrote memory {PointId} for session {SessionId}", 
                    pointId, sessionId);
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Failed to write memory: {StatusCode} - {Error}", 
                    response.StatusCode, error);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error writing memory for session {SessionId}", sessionId);
        }
    }

    /// <summary>
    /// Search for similar memories
    /// </summary>
    public async Task<List<MemorySearchResult>> SearchMemoriesAsync(
        float[] queryEmbedding,
        string userId,
        int limit = 5,
        float minScore = 0.7f)
    {
        try
        {
            var request = new
            {
                vector = queryEmbedding,
                limit = limit,
                score_threshold = minScore,
                with_payload = true,
                filter = new
                {
                    must = new[]
                    {
                        new
                        {
                            key = "user_id",
                            @match = new { value = userId }
                        }
                    }
                }
            };

            var json = JsonSerializer.Serialize(request);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(
                $"/collections/{_qdrantSettings.DefaultCollection}/points/search",
                content);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Failed to search memories: {StatusCode} - {Error}", 
                    response.StatusCode, error);
                return new List<MemorySearchResult>();
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            var searchResponse = JsonSerializer.Deserialize<QdrantSearchResponse>(responseJson);

            return searchResponse?.Result?.Select(r => new MemorySearchResult
            {
                Id = r.Id,
                Score = r.Score,
                Content = r.Payload?.ContainsKey("content") == true 
                    ? r.Payload["content"].ToString() 
                    : string.Empty,
                SessionId = r.Payload?.ContainsKey("session_id") == true 
                    ? r.Payload["session_id"].ToString() 
                    : string.Empty,
                Timestamp = r.Payload?.ContainsKey("timestamp") == true 
                    ? DateTime.Parse(r.Payload["timestamp"].ToString()!) 
                    : DateTime.MinValue
            }).ToList() ?? new List<MemorySearchResult>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching memories");
            return new List<MemorySearchResult>();
        }
    }

    /// <summary>
    /// Delete memories for a session
    /// </summary>
    public async Task DeleteSessionMemoriesAsync(string sessionId)
    {
        try
        {
            var request = new
            {
                filter = new
                {
                    must = new[]
                    {
                        new
                        {
                            key = "session_id",
                            @match = new { value = sessionId }
                        }
                    }
                }
            };

            var json = JsonSerializer.Serialize(request);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(
                $"/collections/{_qdrantSettings.DefaultCollection}/points/delete",
                content);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Deleted memories for session {SessionId}", sessionId);
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Failed to delete memories: {StatusCode} - {Error}", 
                    response.StatusCode, error);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting memories for session {SessionId}", sessionId);
        }
    }
}

/// <summary>
/// Result of memory search
/// </summary>
public class MemorySearchResult
{
    public string Id { get; set; } = string.Empty;
    public float Score { get; set; }
    public string Content { get; set; } = string.Empty;
    public string SessionId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

/// <summary>
/// Qdrant search response
/// </summary>
internal class QdrantSearchResponse
{
    public List<QdrantSearchResult>? Result { get; set; }
}

/// <summary>
/// Qdrant search result
/// </summary>
internal class QdrantSearchResult
{
    public string Id { get; set; } = string.Empty;
    public float Score { get; set; }
    public Dictionary<string, object>? Payload { get; set; }
}
