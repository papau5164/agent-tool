using System.Text.Json;

namespace AgentTool.Api.Skills;

/// <summary>
/// Client for Model Context Protocol (MCP) servers
/// </summary>
public class McpClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<McpClient> _logger;

    public McpClient(IHttpClientFactory httpClientFactory, ILogger<McpClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    /// <summary>
    /// List available tools from an MCP server
    /// </summary>
    public async Task<List<McpTool>> ListToolsAsync(string serverUrl, CancellationToken cancellationToken = default)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            var request = new McpRequest
            {
                JsonRpc = "2.0",
                Id = Guid.NewGuid().ToString(),
                Method = "tools/list"
            };

            var json = JsonSerializer.Serialize(request);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            
            var response = await client.PostAsync($"{serverUrl}/mcp", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            var mcpResponse = JsonSerializer.Deserialize<McpResponse<McpToolsListResult>>(responseJson);

            return mcpResponse?.Result?.Tools ?? new List<McpTool>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to list tools from MCP server {ServerUrl}", serverUrl);
            return new List<McpTool>();
        }
    }

    /// <summary>
    /// Call a tool on an MCP server
    /// </summary>
    public async Task<McpToolResult> CallToolAsync(
        string serverUrl, 
        string toolName, 
        Dictionary<string, object> arguments,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            var request = new McpRequest
            {
                JsonRpc = "2.0",
                Id = Guid.NewGuid().ToString(),
                Method = "tools/call",
                Params = new Dictionary<string, object>
                {
                    ["name"] = toolName,
                    ["arguments"] = arguments
                }
            };

            var json = JsonSerializer.Serialize(request);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            
            var response = await client.PostAsync($"{serverUrl}/mcp", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            var mcpResponse = JsonSerializer.Deserialize<McpResponse<McpToolResult>>(responseJson);

            return mcpResponse?.Result ?? new McpToolResult { IsError = true, Content = "No result returned" };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to call tool {ToolName} on MCP server {ServerUrl}", toolName, serverUrl);
            return new McpToolResult 
            { 
                IsError = true, 
                Content = $"Error calling tool: {ex.Message}" 
            };
        }
    }
}

/// <summary>
/// MCP JSON-RPC request
/// </summary>
public class McpRequest
{
    public string JsonRpc { get; set; } = "2.0";
    public string Id { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public object? Params { get; set; }
}

/// <summary>
/// MCP JSON-RPC response
/// </summary>
public class McpResponse<T>
{
    public string JsonRpc { get; set; } = "2.0";
    public string Id { get; set; } = string.Empty;
    public T? Result { get; set; }
    public McpError? Error { get; set; }
}

/// <summary>
/// MCP error
/// </summary>
public class McpError
{
    public int Code { get; set; }
    public string Message { get; set; } = string.Empty;
    public object? Data { get; set; }
}

/// <summary>
/// MCP tool definition
/// </summary>
public class McpTool
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public JsonElement? InputSchema { get; set; }
}

/// <summary>
/// MCP tools list result
/// </summary>
public class McpToolsListResult
{
    public List<McpTool> Tools { get; set; } = new();
}

/// <summary>
/// MCP tool call result
/// </summary>
public class McpToolResult
{
    public string Content { get; set; } = string.Empty;
    public bool IsError { get; set; }
}
