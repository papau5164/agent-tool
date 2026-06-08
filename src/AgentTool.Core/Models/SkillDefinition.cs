using System.Text.Json.Serialization;

namespace AgentTool.Core.Models;

/// <summary>
/// Skill definition model representing a skill YAML configuration
/// </summary>
public class SkillDefinition
{
    [JsonPropertyName("metadata")]
    public SkillMetadata Metadata { get; set; } = new();

    [JsonPropertyName("triggers")]
    public SkillTriggers? Triggers { get; set; }

    [JsonPropertyName("tools")]
    public List<SkillTool> Tools { get; set; } = new();

    [JsonPropertyName("rag")]
    public SkillRagConfig? Rag { get; set; }

    [JsonPropertyName("prompts")]
    public SkillPrompts Prompts { get; set; } = new();

    [JsonPropertyName("constraints")]
    public SkillConstraints? Constraints { get; set; }
}

/// <summary>
/// Skill metadata
/// </summary>
public class SkillMetadata
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0.0";

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("tags")]
    public List<string> Tags { get; set; } = new();

    [JsonPropertyName("author")]
    public string? Author { get; set; }

    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;
}

/// <summary>
/// Skill trigger configuration
/// </summary>
public class SkillTriggers
{
    [JsonPropertyName("keywords")]
    public List<string> Keywords { get; set; } = new();

    [JsonPropertyName("intent_patterns")]
    public List<string> IntentPatterns { get; set; } = new();

    [JsonPropertyName("contexts")]
    public List<string> Contexts { get; set; } = new();
}

/// <summary>
/// Skill tool definition
/// </summary>
public class SkillTool
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = "api"; // api, mcp, file, db

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("config")]
    public Dictionary<string, object> Config { get; set; } = new();

    [JsonPropertyName("parameters")]
    public List<ToolParameter> Parameters { get; set; } = new();
}

/// <summary>
/// Tool parameter definition
/// </summary>
public class ToolParameter
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = "string"; // string, number, boolean, object

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("required")]
    public bool Required { get; set; } = true;

    [JsonPropertyName("default")]
    public object? Default { get; set; }
}

/// <summary>
/// Skill RAG configuration
/// </summary>
public class SkillRagConfig
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = false;

    [JsonPropertyName("collections")]
    public List<string> Collections { get; set; } = new();

    [JsonPropertyName("max_results")]
    public int MaxResults { get; set; } = 5;

    [JsonPropertyName("min_score")]
    public float MinScore { get; set; } = 0.7f;

    [JsonPropertyName("inject_mode")]
    public string InjectMode { get; set; } = "context"; // context, system, user
}

/// <summary>
/// Skill prompt templates
/// </summary>
public class SkillPrompts
{
    [JsonPropertyName("system")]
    public string System { get; set; } = string.Empty;

    [JsonPropertyName("intent_detection")]
    public string? IntentDetection { get; set; }

    [JsonPropertyName("tool_selection")]
    public string? ToolSelection { get; set; }

    [JsonPropertyName("response_format")]
    public string? ResponseFormat { get; set; }
}

/// <summary>
/// Skill constraints and guardrails
/// </summary>
public class SkillConstraints
{
    [JsonPropertyName("max_tool_calls")]
    public int MaxToolCalls { get; set; } = 5;

    [JsonPropertyName("timeout_seconds")]
    public int TimeoutSeconds { get; set; } = 30;

    [JsonPropertyName("allowed_domains")]
    public List<string> AllowedDomains { get; set; } = new();

    [JsonPropertyName("blocked_keywords")]
    public List<string> BlockedKeywords { get; set; } = new();

    [JsonPropertyName("require_approval")]
    public bool RequireApproval { get; set; } = false;
}
