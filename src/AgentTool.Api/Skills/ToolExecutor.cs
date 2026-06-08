using AgentTool.Core.Models;
using System.Text;
using System.Text.Json;

namespace AgentTool.Api.Skills;

/// <summary>
/// Service for executing skill tools
/// </summary>
public class ToolExecutor
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<ToolExecutor> _logger;

    public ToolExecutor(IHttpClientFactory httpClientFactory, ILogger<ToolExecutor> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    /// <summary>
    /// Execute a tool with the given parameters
    /// </summary>
    public async Task<ToolExecutionResult> ExecuteAsync(
        SkillTool tool, 
        Dictionary<string, object> parameters,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Executing tool {ToolId} of type {ToolType}", tool.Id, tool.Type);

            var result = tool.Type.ToLowerInvariant() switch
            {
                "api" => await ExecuteApiToolAsync(tool, parameters, cancellationToken),
                "file" => await ExecuteFileToolAsync(tool, parameters, cancellationToken),
                "db" => await ExecuteDatabaseToolAsync(tool, parameters, cancellationToken),
                "mcp" => await ExecuteMcpToolAsync(tool, parameters, cancellationToken),
                _ => throw new NotSupportedException($"Tool type '{tool.Type}' is not supported")
            };

            _logger.LogInformation("Tool {ToolId} executed successfully", tool.Id);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to execute tool {ToolId}", tool.Id);
            return new ToolExecutionResult
            {
                Success = false,
                Error = ex.Message,
                ToolId = tool.Id
            };
        }
    }

    private async Task<ToolExecutionResult> ExecuteApiToolAsync(
        SkillTool tool, 
        Dictionary<string, object> parameters,
        CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();
        
        var method = tool.Config.TryGetValue("method", out var m) ? m.ToString()!.ToUpperInvariant() : "GET";
        var url = tool.Config.TryGetValue("url", out var u) ? u.ToString()! : throw new InvalidOperationException("API tool requires 'url' in config");
        
        // Replace URL parameters
        foreach (var param in parameters)
        {
            url = url.Replace($"{{{param.Key}}}", param.Value?.ToString());
        }

        var request = new HttpRequestMessage(new HttpMethod(method), url);

        // Add headers
        if (tool.Config.TryGetValue("headers", out var headers) && headers is Dictionary<object, object> headerDict)
        {
            foreach (var header in headerDict)
            {
                request.Headers.TryAddWithoutValidation(header.Key.ToString()!, header.Value?.ToString());
            }
        }

        // Add body for POST/PUT
        if ((method == "POST" || method == "PUT") && tool.Config.TryGetValue("body_template", out var bodyTemplate))
        {
            var body = bodyTemplate.ToString()!;
            foreach (var param in parameters)
            {
                body = body.Replace($"{{{param.Key}}}", JsonSerializer.Serialize(param.Value));
            }
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }

        var response = await client.SendAsync(request, cancellationToken);
        var content = await response.Content.ReadAsStringAsync(cancellationToken);

        return new ToolExecutionResult
        {
            Success = response.IsSuccessStatusCode,
            ToolId = tool.Id,
            Data = content,
            StatusCode = (int)response.StatusCode
        };
    }

    private async Task<ToolExecutionResult> ExecuteFileToolAsync(
        SkillTool tool, 
        Dictionary<string, object> parameters,
        CancellationToken cancellationToken)
    {
        var operation = tool.Config.TryGetValue("operation", out var op) ? op.ToString()! : "read";
        var path = tool.Config.TryGetValue("path", out var p) ? p.ToString()! : throw new InvalidOperationException("File tool requires 'path' in config");

        // Replace parameters in path
        foreach (var param in parameters)
        {
            path = path.Replace($"{{{param.Key}}}", param.Value?.ToString());
        }

        string? data = null;

        switch (operation.ToLowerInvariant())
        {
            case "read":
                if (File.Exists(path))
                {
                    data = await File.ReadAllTextAsync(path, cancellationToken);
                }
                else
                {
                    return new ToolExecutionResult
                    {
                        Success = false,
                        ToolId = tool.Id,
                        Error = $"File not found: {path}"
                    };
                }
                break;

            case "list":
                if (Directory.Exists(path))
                {
                    var files = Directory.GetFiles(path);
                    data = JsonSerializer.Serialize(files);
                }
                else
                {
                    return new ToolExecutionResult
                    {
                        Success = false,
                        ToolId = tool.Id,
                        Error = $"Directory not found: {path}"
                    };
                }
                break;

            default:
                return new ToolExecutionResult
                {
                    Success = false,
                    ToolId = tool.Id,
                    Error = $"Unsupported file operation: {operation}"
                };
        }

        return new ToolExecutionResult
        {
            Success = true,
            ToolId = tool.Id,
            Data = data
        };
    }

    private async Task<ToolExecutionResult> ExecuteDatabaseToolAsync(
        SkillTool tool, 
        Dictionary<string, object> parameters,
        CancellationToken cancellationToken)
    {
        // Database tool execution - placeholder for now
        // In a real implementation, this would use a database connection
        _logger.LogWarning("Database tool execution not yet implemented");
        
        return new ToolExecutionResult
        {
            Success = false,
            ToolId = tool.Id,
            Error = "Database tool execution not yet implemented"
        };
    }

    private async Task<ToolExecutionResult> ExecuteMcpToolAsync(
        SkillTool tool, 
        Dictionary<string, object> parameters,
        CancellationToken cancellationToken)
    {
        // MCP tool execution - will be implemented in Phase 3.4
        _logger.LogWarning("MCP tool execution not yet implemented");
        
        return new ToolExecutionResult
        {
            Success = false,
            ToolId = tool.Id,
            Error = "MCP tool execution not yet implemented"
        };
    }
}

/// <summary>
/// Result of tool execution
/// </summary>
public class ToolExecutionResult
{
    public bool Success { get; set; }
    public string ToolId { get; set; } = string.Empty;
    public string? Data { get; set; }
    public string? Error { get; set; }
    public int? StatusCode { get; set; }
}
