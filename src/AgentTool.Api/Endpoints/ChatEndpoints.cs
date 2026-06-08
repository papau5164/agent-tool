using System.Text;
using System.Text.Json;
using AgentTool.Api.Data;
using AgentTool.Api.Llm;
using AgentTool.Api.Services;
using AgentTool.Core.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;

namespace AgentTool.Api.Endpoints;

/// <summary>
/// Chat endpoints for conversation management
/// </summary>
public static class ChatEndpoints
{
    public static void MapChatEndpoints(this WebApplication app)
    {
        var chatGroup = app.MapGroup("/api/chat");

        chatGroup.MapPost("/", CreateChatAsync)
            .RequireAuthorization();

        chatGroup.MapPost("/stream", StreamChatAsync)
            .RequireAuthorization();

        chatGroup.MapGet("/{sessionId}", GetChatAsync)
            .RequireAuthorization();

        chatGroup.MapDelete("/{sessionId}", DeleteChatAsync)
            .RequireAuthorization();
    }

    /// <summary>
    /// Create a new chat session and send a message
    /// </summary>
    private static async Task<IResult> CreateChatAsync(
        [FromBody] CreateChatRequest request,
        SessionManager sessionManager,
        LlmProviderService llmService,
        ContextAssemblyEngine contextEngine,
        HttpContext httpContext)
    {
        var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Results.Unauthorized();

        // Create session
        var session = await sessionManager.CreateSessionAsync(userId, request.Title);
        
        // Add user message
        var userMessage = await sessionManager.AddMessageAsync(
            session.Id,
            MessageRole.User,
            request.Message);

        // Get LLM provider
        var provider = llmService.GetDefaultProvider();
        var client = llmService.GetClient(provider.Id);

        // Assemble context
        var context = await contextEngine.AssembleContextAsync(session);

        // Convert to ChatMessage format
        var chatMessages = new List<ChatMessage>();
        
        if (!string.IsNullOrEmpty(context.SystemPrompt))
        {
            chatMessages.Add(new ChatMessage(ChatRole.System, context.SystemPrompt));
        }

        foreach (var msg in context.Messages)
        {
            var role = msg.Role switch
            {
                MessageRole.User => ChatRole.User,
                MessageRole.Assistant => ChatRole.Assistant,
                MessageRole.System => ChatRole.System,
                _ => ChatRole.User
            };
            chatMessages.Add(new ChatMessage(role, msg.Content));
        }

        // Add current message
        chatMessages.Add(new ChatMessage(ChatRole.User, request.Message));

        // Call LLM
        await sessionManager.UpdateSessionStatusAsync(session.Id, SessionStatus.Running);
        
        var response = await client.CompleteAsync(chatMessages);
        
        var assistantMessage = await sessionManager.AddMessageAsync(
            session.Id,
            MessageRole.Assistant,
            response.Message.Text ?? string.Empty);

        await sessionManager.UpdateSessionStatusAsync(session.Id, SessionStatus.Idle);

        return Results.Ok(new CreateChatResponse
        {
            SessionId = session.Id,
            UserMessage = userMessage,
            AssistantMessage = assistantMessage
        });
    }

    /// <summary>
    /// Stream chat response using Server-Sent Events
    /// </summary>
    private static async Task StreamChatAsync(
        [FromBody] StreamChatRequest request,
        SessionManager sessionManager,
        LlmProviderService llmService,
        ContextAssemblyEngine contextEngine,
        HttpContext httpContext)
    {
        var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            httpContext.Response.StatusCode = 401;
            return;
        }

        // Set SSE headers
        httpContext.Response.ContentType = "text/event-stream";
        httpContext.Response.Headers.CacheControl = "no-cache";
        httpContext.Response.Headers.Connection = "keep-alive";

        // Get or create session
        SessionEntity session;
        if (string.IsNullOrEmpty(request.SessionId))
        {
            session = await sessionManager.CreateSessionAsync(userId, request.Title);
            await SendSseEventAsync(httpContext, "session_created", new { sessionId = session.Id });
        }
        else
        {
            session = await sessionManager.GetSessionAsync(request.SessionId);
            if (session == null || session.UserId != userId)
            {
                httpContext.Response.StatusCode = 404;
                return;
            }
        }

        // Add user message
        var userMessage = await sessionManager.AddMessageAsync(
            session.Id,
            MessageRole.User,
            request.Message);

        await SendSseEventAsync(httpContext, "user_message", userMessage);

        // Get LLM provider
        var provider = llmService.GetDefaultProvider();
        var client = llmService.GetClient(provider.Id);

        // Assemble context
        var context = await contextEngine.AssembleContextAsync(session);

        // Convert to ChatMessage format
        var chatMessages = new List<ChatMessage>();
        
        if (!string.IsNullOrEmpty(context.SystemPrompt))
        {
            chatMessages.Add(new ChatMessage(ChatRole.System, context.SystemPrompt));
        }

        foreach (var msg in context.Messages)
        {
            var role = msg.Role switch
            {
                MessageRole.User => ChatRole.User,
                MessageRole.Assistant => ChatRole.Assistant,
                MessageRole.System => ChatRole.System,
                _ => ChatRole.User
            };
            chatMessages.Add(new ChatMessage(role, msg.Content));
        }

        // Stream response
        await sessionManager.UpdateSessionStatusAsync(session.Id, SessionStatus.Running);
        await SendSseEventAsync(httpContext, "status", new { status = "running" });

        var fullResponse = new StringBuilder();

        try
        {
            await foreach (var update in client.CompleteStreamingAsync(chatMessages))
            {
                if (!string.IsNullOrEmpty(update.Text))
                {
                    fullResponse.Append(update.Text);
                    await SendSseEventAsync(httpContext, "chunk", new { text = update.Text });
                }
            }

            // Save assistant message
            var assistantMessage = await sessionManager.AddMessageAsync(
                session.Id,
                MessageRole.Assistant,
                fullResponse.ToString());

            await SendSseEventAsync(httpContext, "assistant_message", assistantMessage);
            await sessionManager.UpdateSessionStatusAsync(session.Id, SessionStatus.Idle);
            await SendSseEventAsync(httpContext, "status", new { status = "idle" });
            await SendSseEventAsync(httpContext, "done", new { });
        }
        catch (Exception ex)
        {
            await SendSseEventAsync(httpContext, "error", new { message = ex.Message });
            await sessionManager.UpdateSessionStatusAsync(session.Id, SessionStatus.Error);
        }
    }

    /// <summary>
    /// Get a chat session with messages
    /// </summary>
    private static async Task<IResult> GetChatAsync(
        string sessionId,
        SessionManager sessionManager,
        HttpContext httpContext)
    {
        var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Results.Unauthorized();

        var session = await sessionManager.GetSessionAsync(sessionId);
        if (session == null || session.UserId != userId)
            return Results.NotFound();

        return Results.Ok(session);
    }

    /// <summary>
    /// Delete a chat session
    /// </summary>
    private static async Task<IResult> DeleteChatAsync(
        string sessionId,
        SessionManager sessionManager,
        HttpContext httpContext)
    {
        var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return Results.Unauthorized();

        var session = await sessionManager.GetSessionAsync(sessionId);
        if (session == null || session.UserId != userId)
            return Results.NotFound();

        await sessionManager.DeleteSessionAsync(sessionId);
        return Results.NoContent();
    }

    /// <summary>
    /// Send an SSE event to the client
    /// </summary>
    private static async Task SendSseEventAsync(HttpContext context, string eventName, object data)
    {
        var json = JsonSerializer.Serialize(data);
        var sseMessage = $"event: {eventName}\ndata: {json}\n\n";
        await context.Response.WriteAsync(sseMessage);
        await context.Response.Body.FlushAsync();
    }
}

/// <summary>
/// Request to create a new chat
/// </summary>
public class CreateChatRequest
{
    public string Message { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? ProviderId { get; set; }
    public string? ModelId { get; set; }
}

/// <summary>
/// Response for creating a new chat
/// </summary>
public class CreateChatResponse
{
    public string SessionId { get; set; } = string.Empty;
    public MessageEntity UserMessage { get; set; } = new();
    public MessageEntity AssistantMessage { get; set; } = new();
}

/// <summary>
/// Request to stream chat
/// </summary>
public class StreamChatRequest
{
    public string? SessionId { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? ProviderId { get; set; }
    public string? ModelId { get; set; }
}
