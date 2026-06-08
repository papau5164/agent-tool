using Microsoft.Extensions.AI;

namespace AgentTool.Api.Llm;

/// <summary>
/// Adapter that wraps ICustomLlmAdapter to implement IChatClient
/// </summary>
public class CustomLlmAdapterChatClient : IChatClient
{
    private readonly ICustomLlmAdapter _adapter;

    public CustomLlmAdapterChatClient(ICustomLlmAdapter adapter)
    {
        _adapter = adapter;
    }

    public ChatClientMetadata Metadata => new("custom-adapter", null);

    public async Task<ChatCompletion> CompleteAsync(
        IList<ChatMessage> chatMessages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var request = ConvertToCustomRequest(chatMessages, options);
        var response = await _adapter.CompleteAsync(request, cancellationToken);
        
        return ConvertToChatCompletion(response);
    }

    public async IAsyncEnumerable<StreamingChatCompletionUpdate> CompleteStreamingAsync(
        IList<ChatMessage> chatMessages,
        ChatOptions? options = null,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var request = ConvertToCustomRequest(chatMessages, options);
        request.Stream = true;

        await foreach (var chunk in _adapter.StreamAsync(request, cancellationToken))
        {
            yield return new StreamingChatCompletionUpdate
            {
                Text = chunk.Content
            };
        }
    }

    public TService? GetService<TService>(object? key = null) where TService : class
    {
        return null;
    }

    public void Dispose()
    {
        // No resources to dispose
    }

    private CustomChatRequest ConvertToCustomRequest(IList<ChatMessage> chatMessages, ChatOptions? options)
    {
        var request = new CustomChatRequest
        {
            Model = options?.ModelId ?? "default",
            Temperature = options?.Temperature,
            MaxTokens = options?.MaxOutputTokens,
            Messages = chatMessages.Select(m => new CustomChatMessage
            {
                Role = m.Role.ToString().ToLower(),
                Content = m.Text ?? string.Empty
            }).ToList()
        };

        return request;
    }

    private ChatCompletion ConvertToChatCompletion(CustomChatResponse response)
    {
        var message = new ChatMessage(ChatRole.Assistant, response.Content);

        return new ChatCompletion(message)
        {
            ModelId = response.Model,
            FinishReason = response.FinishReason switch
            {
                "stop" => ChatFinishReason.Stop,
                "length" => ChatFinishReason.Length,
                "tool_calls" => ChatFinishReason.ToolCalls,
                _ => ChatFinishReason.Stop
            },
            Usage = response.Usage != null ? new UsageDetails
            {
                InputTokenCount = response.Usage.PromptTokens,
                OutputTokenCount = response.Usage.CompletionTokens,
                TotalTokenCount = response.Usage.TotalTokens
            } : null
        };
    }
}
