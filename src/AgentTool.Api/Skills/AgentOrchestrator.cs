using AgentTool.Api.Data;
using AgentTool.Api.Llm;
using AgentTool.Api.Services;
using AgentTool.Core.Models;
using Microsoft.Extensions.AI;
using System.Text.Json;

namespace AgentTool.Api.Skills;

/// <summary>
/// Orchestrates the agent workflow: intent detection → skill selection → tool execution → response generation
/// </summary>
public class AgentOrchestrator
{
    private readonly SkillRegistry _skillRegistry;
    private readonly ToolExecutor _toolExecutor;
    private readonly LlmProviderService _llmService;
    private readonly ContextAssemblyEngine _contextEngine;
    private readonly ILogger<AgentOrchestrator> _logger;

    public AgentOrchestrator(
        SkillRegistry skillRegistry,
        ToolExecutor toolExecutor,
        LlmProviderService llmService,
        ContextAssemblyEngine contextEngine,
        ILogger<AgentOrchestrator> logger)
    {
        _skillRegistry = skillRegistry;
        _toolExecutor = toolExecutor;
        _llmService = llmService;
        _contextEngine = contextEngine;
        _logger = logger;
    }

    /// <summary>
    /// Process a user message and generate a response
    /// </summary>
    public async Task<AgentResponse> ProcessMessageAsync(
        SessionEntity session,
        string userMessage,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing message for session {SessionId}", session.Id);

        // Step 1: Detect intent and find matching skill
        var matchingSkills = _skillRegistry.FindMatchingSkills(userMessage);
        
        SkillDefinition? selectedSkill = null;
        if (matchingSkills.Count > 0)
        {
            selectedSkill = await SelectBestSkillAsync(session, userMessage, matchingSkills, cancellationToken);
        }

        // Step 2: If no skill matches, use default conversation
        if (selectedSkill == null)
        {
            _logger.LogDebug("No skill matched, using default conversation");
            return await GenerateDefaultResponseAsync(session, userMessage, cancellationToken);
        }

        _logger.LogInformation("Selected skill {SkillId} for session {SessionId}", 
            selectedSkill.Metadata.Id, session.Id);

        // Step 3: Execute skill tools if needed
        var toolResults = new List<ToolExecutionResult>();
        if (selectedSkill.Tools.Count > 0)
        {
            toolResults = await ExecuteSkillToolsAsync(session, selectedSkill, userMessage, cancellationToken);
        }

        // Step 4: Generate response using skill prompts and tool results
        var response = await GenerateSkillResponseAsync(
            session, 
            selectedSkill, 
            userMessage, 
            toolResults, 
            cancellationToken);

        return response;
    }

    private async Task<SkillDefinition?> SelectBestSkillAsync(
        SessionEntity session,
        string userMessage,
        List<SkillDefinition> matchingSkills,
        CancellationToken cancellationToken)
    {
        if (matchingSkills.Count == 1)
        {
            return matchingSkills[0];
        }

        // Use LLM to select the best skill if multiple match
        var provider = _llmService.GetDefaultProvider();
        var client = _llmService.GetClient(provider.Id);

        var skillDescriptions = string.Join("\n", matchingSkills.Select(s => 
            $"- {s.Metadata.Id}: {s.Metadata.Description}"));

        var prompt = $@"Given the user message and the following available skills, select the most appropriate skill:

{skillDescriptions}

User message: {userMessage}

Respond with only the skill ID (e.g., 'infra-report').";

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, "You are a skill selector. Choose the most appropriate skill for the user's request."),
            new(ChatRole.User, prompt)
        };

        var response = await client.CompleteAsync(messages, cancellationToken: cancellationToken);
        var selectedId = response.Message.Text?.Trim().ToLowerInvariant();

        return matchingSkills.FirstOrDefault(s => 
            s.Metadata.Id.ToLowerInvariant() == selectedId);
    }

    private async Task<List<ToolExecutionResult>> ExecuteSkillToolsAsync(
        SessionEntity session,
        SkillDefinition skill,
        string userMessage,
        CancellationToken cancellationToken)
    {
        var results = new List<ToolExecutionResult>();
        var maxCalls = skill.Constraints?.MaxToolCalls ?? 5;
        var callCount = 0;

        // Use LLM to determine which tools to call and with what parameters
        var provider = _llmService.GetDefaultProvider();
        var client = _llmService.GetClient(provider.Id);

        var toolDescriptions = JsonSerializer.Serialize(skill.Tools.Select(t => new
        {
            t.Id,
            t.Name,
            t.Description,
            Parameters = t.Parameters.Select(p => new { p.Name, p.Type, p.Description, p.Required })
        }));

        var prompt = $@"Given the user message and the following available tools, determine which tools to call and with what parameters.

Tools:
{toolDescriptions}

User message: {userMessage}

Respond with a JSON array of tool calls:
[
  {{
    ""toolId"": ""tool-id"",
    ""parameters"": {{
      ""param1"": ""value1""
    }}
  }}
]

If no tools need to be called, respond with an empty array: []";

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, "You are a tool selector. Determine which tools to call based on the user's request."),
            new(ChatRole.User, prompt)
        };

        var response = await client.CompleteAsync(messages, cancellationToken: cancellationToken);
        
        try
        {
            var toolCalls = JsonSerializer.Deserialize<List<ToolCall>>(
                response.Message.Text ?? "[]",
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (toolCalls != null)
            {
                foreach (var call in toolCalls)
                {
                    if (callCount >= maxCalls)
                    {
                        _logger.LogWarning("Reached max tool calls ({MaxCalls}) for skill {SkillId}", 
                            maxCalls, skill.Metadata.Id);
                        break;
                    }

                    var tool = skill.Tools.FirstOrDefault(t => t.Id == call.ToolId);
                    if (tool != null)
                    {
                        var result = await _toolExecutor.ExecuteAsync(
                            tool, 
                            call.Parameters ?? new Dictionary<string, object>(),
                            cancellationToken);
                        results.Add(result);
                        callCount++;
                    }
                }
            }
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse tool calls from LLM response");
        }

        return results;
    }

    private async Task<AgentResponse> GenerateSkillResponseAsync(
        SessionEntity session,
        SkillDefinition skill,
        string userMessage,
        List<ToolExecutionResult> toolResults,
        CancellationToken cancellationToken)
    {
        var provider = _llmService.GetDefaultProvider();
        var client = _llmService.GetClient(provider.Id);

        // Build context with skill system prompt
        var context = await _contextEngine.AssembleContextAsync(session);
        
        var messages = new List<ChatMessage>();

        // Add skill system prompt
        messages.Add(new ChatMessage(ChatRole.System, skill.Prompts.System));

        // Add conversation history
        foreach (var msg in context.Messages)
        {
            var role = msg.Role switch
            {
                MessageRole.User => ChatRole.User,
                MessageRole.Assistant => ChatRole.Assistant,
                MessageRole.System => ChatRole.System,
                _ => ChatRole.User
            };
            messages.Add(new ChatMessage(role, msg.Content));
        }

        // Add tool results as context
        if (toolResults.Count > 0)
        {
            var toolContext = "Tool execution results:\n" + string.Join("\n\n", 
                toolResults.Select(r => $"Tool: {r.ToolId}\nSuccess: {r.Success}\nResult: {r.Data ?? r.Error}"));
            messages.Add(new ChatMessage(ChatRole.System, toolContext));
        }

        // Add current user message
        messages.Add(new ChatMessage(ChatRole.User, userMessage));

        var response = await client.CompleteAsync(messages, cancellationToken: cancellationToken);

        return new AgentResponse
        {
            Content = response.Message.Text ?? string.Empty,
            SkillId = skill.Metadata.Id,
            ToolResults = toolResults,
            ModelUsed = provider.DefaultModel
        };
    }

    private async Task<AgentResponse> GenerateDefaultResponseAsync(
        SessionEntity session,
        string userMessage,
        CancellationToken cancellationToken)
    {
        var provider = _llmService.GetDefaultProvider();
        var client = _llmService.GetClient(provider.Id);

        var context = await _contextEngine.AssembleContextAsync(session);
        
        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, "You are a helpful AI assistant.")
        };

        foreach (var msg in context.Messages)
        {
            var role = msg.Role switch
            {
                MessageRole.User => ChatRole.User,
                MessageRole.Assistant => ChatRole.Assistant,
                MessageRole.System => ChatRole.System,
                _ => ChatRole.User
            };
            messages.Add(new ChatMessage(role, msg.Content));
        }

        messages.Add(new ChatMessage(ChatRole.User, userMessage));

        var response = await client.CompleteAsync(messages, cancellationToken: cancellationToken);

        return new AgentResponse
        {
            Content = response.Message.Text ?? string.Empty,
            SkillId = null,
            ToolResults = new List<ToolExecutionResult>(),
            ModelUsed = provider.DefaultModel
        };
    }
}

/// <summary>
/// Agent response
/// </summary>
public class AgentResponse
{
    public string Content { get; set; } = string.Empty;
    public string? SkillId { get; set; }
    public List<ToolExecutionResult> ToolResults { get; set; } = new();
    public string ModelUsed { get; set; } = string.Empty;
}

/// <summary>
/// Tool call from LLM
/// </summary>
public class ToolCall
{
    public string ToolId { get; set; } = string.Empty;
    public Dictionary<string, object>? Parameters { get; set; }
}
