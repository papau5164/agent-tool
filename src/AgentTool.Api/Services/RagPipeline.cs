using AgentTool.Core.Configuration;
using AgentTool.Api.Llm;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace AgentTool.Api.Services;

/// <summary>
/// RAG (Retrieval-Augmented Generation) pipeline for context retrieval and injection
/// </summary>
public class RagPipeline
{
    private readonly QdrantSettings _qdrantSettings;
    private readonly LlmProviderService _llmService;
    private readonly HttpClient _httpClient;
    private readonly ILogger<RagPipeline> _logger;

    public RagPipeline(
        IOptions<QdrantSettings> qdrantSettings,
        LlmProviderService llmService,
        IHttpClientFactory httpClientFactory,
        ILogger<RagPipeline> logger)
    {
        _qdrantSettings = qdrantSettings.Value;
        _llmService = llmService;
        _httpClient = httpClientFactory.CreateClient();
        _logger = logger;
    }

    /// <summary>
    /// Retrieve relevant context for a query using RAG
    /// </summary>
    public async Task<RagResult> RetrieveContextAsync(
        string query,
        string collectionName,
        int maxResults = 5,
        float minScore = 0.7f,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Retrieving RAG context for query from collection {CollectionName}", collectionName);

            // Step 1: Generate embedding for the query
            var queryEmbedding = await GenerateQueryEmbeddingAsync(query, cancellationToken);
            
            if (queryEmbedding == null)
            {
                _logger.LogWarning("Failed to generate query embedding");
                return new RagResult
                {
                    Success = false,
                    Error = "Failed to generate query embedding",
                    Contexts = new List<RetrievedContext>()
                };
            }

            // Step 2: Search Qdrant for similar vectors
            var searchResults = await SearchQdrantAsync(
                collectionName, 
                queryEmbedding, 
                maxResults, 
                minScore, 
                cancellationToken);

            if (searchResults.Count == 0)
            {
                _logger.LogInformation("No relevant contexts found in {CollectionName}", collectionName);
                return new RagResult
                {
                    Success = true,
                    Contexts = new List<RetrievedContext>(),
                    Query = query
                };
            }

            // Step 3: Format results
            var contexts = searchResults.Select(r => new RetrievedContext
            {
                Text = r.Payload?.TryGetValue("chunk_text", out var text) == true ? text.ToString() ?? "" : "",
                Score = r.Score,
                Metadata = r.Payload ?? new Dictionary<string, object>()
            }).ToList();

            _logger.LogInformation("Retrieved {Count} relevant contexts with avg score {AvgScore:F3}", 
                contexts.Count, contexts.Average(c => c.Score));

            return new RagResult
            {
                Success = true,
                Contexts = contexts,
                Query = query
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving RAG context for query");
            return new RagResult
            {
                Success = false,
                Error = ex.Message,
                Contexts = new List<RetrievedContext>()
            };
        }
    }

    /// <summary>
    /// Inject retrieved context into a prompt
    /// </summary>
    public string InjectContext(string originalPrompt, RagResult ragResult, string injectionMode = "context")
    {
        if (!ragResult.Success || ragResult.Contexts.Count == 0)
        {
            return originalPrompt;
        }

        var contextText = new StringBuilder();
        contextText.AppendLine("\n\nRelevant context from knowledge base:");
        contextText.AppendLine("---");
        
        foreach (var context in ragResult.Contexts)
        {
            contextText.AppendLine($"\n[Score: {context.Score:F3}]");
            contextText.AppendLine(context.Text);
            contextText.AppendLine();
        }
        
        contextText.AppendLine("---");

        return injectionMode.ToLowerInvariant() switch
        {
            "prepend" => contextText.ToString() + "\n\n" + originalPrompt,
            "append" => originalPrompt + contextText.ToString(),
            "context" => InjectAsContext(originalPrompt, contextText.ToString()),
            _ => originalPrompt + contextText.ToString()
        };
    }

    private string InjectAsContext(string prompt, string context)
    {
        // Insert context before the actual question/instruction
        var lines = prompt.Split('\n');
        if (lines.Length > 1)
        {
            var lastLine = lines[^1];
            var rest = string.Join('\n', lines[..^1]);
            return rest + context + "\n" + lastLine;
        }
        return context + "\n\n" + prompt;
    }

    /// <summary>
    /// Generate embedding for a query
    /// </summary>
    private async Task<float[]?> GenerateQueryEmbeddingAsync(
        string query,
        CancellationToken cancellationToken)
    {
        try
        {
            // For now, use a simple mock embedding
            // In production, this should call an embedding API (OpenAI, Azure, etc.)
            var mockEmbedding = new float[1536];
            var random = new Random(query.GetHashCode());
            for (int i = 0; i < mockEmbedding.Length; i++)
            {
                mockEmbedding[i] = (float)(random.NextDouble() * 2 - 1);
            }
            
            await Task.CompletedTask; // Make it async-ready
            return mockEmbedding;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating query embedding");
            return null;
        }
    }

    /// <summary>
    /// Search Qdrant for similar vectors
    /// </summary>
    private async Task<List<QdrantSearchResult>> SearchQdrantAsync(
        string collectionName,
        float[] queryVector,
        int limit,
        float minScore,
        CancellationToken cancellationToken)
    {
        try
        {
            var searchUrl = $"http://{_qdrantSettings.Host}:{_qdrantSettings.HttpPort}/collections/{collectionName}/points/search";
            
            var searchPayload = new
            {
                vector = queryVector,
                limit = limit,
                score_threshold = minScore,
                with_payload = true,
                with_vector = false
            };

            var response = await _httpClient.PostAsJsonAsync(searchUrl, searchPayload, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("Qdrant search failed: {Error}", errorContent);
                return new List<QdrantSearchResult>();
            }

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var searchResponse = JsonSerializer.Deserialize<QdrantSearchResponse>(responseContent);

            return searchResponse?.Result ?? new List<QdrantSearchResult>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching Qdrant");
            return new List<QdrantSearchResult>();
        }
    }
}

/// <summary>
/// RAG pipeline result
/// </summary>
public class RagResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public List<RetrievedContext> Contexts { get; set; } = new();
    public string Query { get; set; } = string.Empty;
}

/// <summary>
/// Retrieved context from RAG
/// </summary>
public class RetrievedContext
{
    public string Text { get; set; } = string.Empty;
    public float Score { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
}
