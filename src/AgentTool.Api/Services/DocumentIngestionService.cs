using AgentTool.Core.Configuration;
using AgentTool.Api.Llm;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace AgentTool.Api.Services;

/// <summary>
/// Service for document ingestion into Qdrant vector database
/// </summary>
public class DocumentIngestionService
{
    private readonly QdrantSettings _qdrantSettings;
    private readonly LlmProviderService _llmService;
    private readonly HttpClient _httpClient;
    private readonly ILogger<DocumentIngestionService> _logger;

    public DocumentIngestionService(
        IOptions<QdrantSettings> qdrantSettings,
        LlmProviderService llmService,
        IHttpClientFactory httpClientFactory,
        ILogger<DocumentIngestionService> logger)
    {
        _qdrantSettings = qdrantSettings.Value;
        _llmService = llmService;
        _httpClient = httpClientFactory.CreateClient();
        _logger = logger;
    }

    /// <summary>
    /// Create a new Qdrant collection
    /// </summary>
    public async Task<bool> CreateCollectionAsync(
        string collectionName,
        int vectorSize = 1536,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var url = $"http://{_qdrantSettings.Host}:{_qdrantSettings.HttpPort}/collections/{collectionName}";
            
            var payload = new
            {
                vectors = new
                {
                    size = vectorSize,
                    distance = "Cosine"
                }
            };

            var response = await _httpClient.PutAsJsonAsync(url, payload, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Created Qdrant collection {CollectionName}", collectionName);
                return true;
            }

            _logger.LogWarning("Failed to create collection {CollectionName}: {StatusCode}", 
                collectionName, response.StatusCode);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating collection {CollectionName}", collectionName);
            return false;
        }
    }

    /// <summary>
    /// Delete a Qdrant collection
    /// </summary>
    public async Task<bool> DeleteCollectionAsync(
        string collectionName,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var url = $"http://{_qdrantSettings.Host}:{_qdrantSettings.HttpPort}/collections/{collectionName}";
            var response = await _httpClient.DeleteAsync(url, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Deleted Qdrant collection {CollectionName}", collectionName);
                return true;
            }

            _logger.LogWarning("Failed to delete collection {CollectionName}: {StatusCode}", 
                collectionName, response.StatusCode);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting collection {CollectionName}", collectionName);
            return false;
        }
    }

    /// <summary>
    /// Ingest a document into a Qdrant collection
    /// </summary>
    public async Task<IngestionResult> IngestDocumentAsync(
        string collectionName,
        string documentContent,
        Dictionary<string, object>? metadata = null,
        int chunkSize = 500,
        int chunkOverlap = 50,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Ingesting document into collection {CollectionName}", collectionName);

            // Step 1: Chunk the document
            var chunks = ChunkDocument(documentContent, chunkSize, chunkOverlap);
            _logger.LogInformation("Split document into {ChunkCount} chunks", chunks.Count);

            // Step 2: Generate embeddings for each chunk
            var embeddings = await GenerateEmbeddingsAsync(chunks, cancellationToken);
            
            if (embeddings.Count != chunks.Count)
            {
                throw new InvalidOperationException("Embedding count does not match chunk count");
            }

            // Step 3: Upload to Qdrant
            var points = new List<object>();
            for (int i = 0; i < chunks.Count; i++)
            {
                var pointMetadata = new Dictionary<string, object>(metadata ?? new Dictionary<string, object>())
                {
                    ["chunk_index"] = i,
                    ["chunk_text"] = chunks[i],
                    ["total_chunks"] = chunks.Count
                };

                points.Add(new
                {
                    id = Guid.NewGuid().ToString(),
                    vector = embeddings[i],
                    payload = pointMetadata
                });
            }

            var uploadUrl = $"http://{_qdrantSettings.Host}:{_qdrantSettings.HttpPort}/collections/{collectionName}/points";
            var uploadPayload = new { points = points };
            
            var response = await _httpClient.PutAsJsonAsync(uploadUrl, uploadPayload, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Successfully ingested {ChunkCount} chunks into {CollectionName}", 
                    chunks.Count, collectionName);
                
                return new IngestionResult
                {
                    Success = true,
                    ChunksProcessed = chunks.Count,
                    CollectionName = collectionName
                };
            }

            var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("Failed to upload points to Qdrant: {Error}", errorContent);
            
            return new IngestionResult
            {
                Success = false,
                Error = $"Upload failed: {response.StatusCode}",
                ChunksProcessed = 0,
                CollectionName = collectionName
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error ingesting document into {CollectionName}", collectionName);
            return new IngestionResult
            {
                Success = false,
                Error = ex.Message,
                ChunksProcessed = 0,
                CollectionName = collectionName
            };
        }
    }

    /// <summary>
    /// Chunk a document into smaller pieces
    /// </summary>
    private List<string> ChunkDocument(string content, int chunkSize, int chunkOverlap)
    {
        var chunks = new List<string>();
        
        if (string.IsNullOrEmpty(content))
            return chunks;

        // Simple chunking by character count with overlap
        int position = 0;
        while (position < content.Length)
        {
            int end = Math.Min(position + chunkSize, content.Length);
            var chunk = content.Substring(position, end - position);
            chunks.Add(chunk);
            
            position += chunkSize - chunkOverlap;
            
            if (position >= content.Length)
                break;
        }

        return chunks;
    }

    /// <summary>
    /// Generate embeddings for a list of text chunks
    /// </summary>
    private async Task<List<float[]>> GenerateEmbeddingsAsync(
        List<string> chunks,
        CancellationToken cancellationToken)
    {
        var embeddings = new List<float[]>();
        var provider = _llmService.GetDefaultProvider();
        
        // For now, use a simple mock embedding
        // In production, this should call an embedding API (OpenAI, Azure, etc.)
        foreach (var chunk in chunks)
        {
            // Mock embedding - replace with actual embedding API call
            var mockEmbedding = new float[1536];
            var random = new Random(chunk.GetHashCode());
            for (int i = 0; i < mockEmbedding.Length; i++)
            {
                mockEmbedding[i] = (float)(random.NextDouble() * 2 - 1);
            }
            embeddings.Add(mockEmbedding);
        }

        _logger.LogDebug("Generated {Count} embeddings", embeddings.Count);
        return embeddings;
    }
}

/// <summary>
/// Result of document ingestion
/// </summary>
public class IngestionResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public int ChunksProcessed { get; set; }
    public string CollectionName { get; set; } = string.Empty;
}
