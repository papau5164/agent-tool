using AgentTool.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AgentTool.Api.Endpoints;

/// <summary>
/// Endpoints for RAG (Retrieval-Augmented Generation) operations
/// </summary>
public static class RagEndpoints
{
    public static void MapRagEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/rag")
            .WithTags("RAG");

        // Collection management
        group.MapPost("/collections/{collectionName}", CreateCollection)
            .WithName("CreateCollection")
            .WithDescription("Create a new Qdrant collection");

        group.MapDelete("/collections/{collectionName}", DeleteCollection)
            .WithName("DeleteCollection")
            .WithDescription("Delete a Qdrant collection");

        // Document ingestion
        group.MapPost("/collections/{collectionName}/ingest", IngestDocument)
            .WithName("IngestDocument")
            .WithDescription("Ingest a document into a collection");

        group.MapPost("/collections/{collectionName}/ingest-file", IngestFile)
            .WithName("IngestFile")
            .WithDescription("Ingest a file into a collection")
            .DisableAntiforgery();

        // RAG retrieval
        group.MapPost("/collections/{collectionName}/retrieve", RetrieveContext)
            .WithName("RetrieveContext")
            .WithDescription("Retrieve relevant context for a query");
    }

    private static async Task<IResult> CreateCollection(
        string collectionName,
        DocumentIngestionService ingestionService,
        [FromQuery] int vectorSize = 1536)
    {
        var success = await ingestionService.CreateCollectionAsync(collectionName, vectorSize);
        
        if (!success)
        {
            return Results.BadRequest(new { error = $"Failed to create collection '{collectionName}'" });
        }

        return Results.Created($"/api/rag/collections/{collectionName}", new
        {
            collectionName,
            vectorSize,
            message = "Collection created successfully"
        });
    }

    private static async Task<IResult> DeleteCollection(
        string collectionName,
        DocumentIngestionService ingestionService)
    {
        var success = await ingestionService.DeleteCollectionAsync(collectionName);
        
        if (!success)
        {
            return Results.NotFound(new { error = $"Collection '{collectionName}' not found or failed to delete" });
        }

        return Results.NoContent();
    }

    private static async Task<IResult> IngestDocument(
        string collectionName,
        [FromBody] IngestDocumentRequest request,
        DocumentIngestionService ingestionService)
    {
        if (string.IsNullOrEmpty(request.Content))
        {
            return Results.BadRequest(new { error = "Document content is required" });
        }

        var result = await ingestionService.IngestDocumentAsync(
            collectionName,
            request.Content,
            request.Metadata,
            request.ChunkSize,
            request.ChunkOverlap);

        if (!result.Success)
        {
            return Results.BadRequest(new { error = result.Error });
        }

        return Results.Ok(new
        {
            result.CollectionName,
            result.ChunksProcessed,
            message = "Document ingested successfully"
        });
    }

    private static async Task<IResult> IngestFile(
        string collectionName,
        HttpRequest httpRequest,
        DocumentIngestionService ingestionService,
        [FromForm] int chunkSize = 500,
        [FromForm] int chunkOverlap = 50)
    {
        var form = await httpRequest.ReadFormAsync();
        var file = form.Files.GetFile("file");

        if (file == null || file.Length == 0)
        {
            return Results.BadRequest(new { error = "File is required" });
        }

        // Read file content
        string content;
        using (var reader = new StreamReader(file.OpenReadStream()))
        {
            content = await reader.ReadToEndAsync();
        }

        // Extract metadata from form
        var metadata = new Dictionary<string, object>
        {
            ["filename"] = file.FileName,
            ["content_type"] = file.ContentType,
            ["size_bytes"] = file.Length,
            ["uploaded_at"] = DateTime.UtcNow
        };

        var result = await ingestionService.IngestDocumentAsync(
            collectionName,
            content,
            metadata,
            chunkSize,
            chunkOverlap);

        if (!result.Success)
        {
            return Results.BadRequest(new { error = result.Error });
        }

        return Results.Ok(new
        {
            result.CollectionName,
            result.ChunksProcessed,
            fileName = file.FileName,
            message = "File ingested successfully"
        });
    }

    private static async Task<IResult> RetrieveContext(
        string collectionName,
        [FromBody] RetrieveContextRequest request,
        RagPipeline ragPipeline)
    {
        if (string.IsNullOrEmpty(request.Query))
        {
            return Results.BadRequest(new { error = "Query is required" });
        }

        var result = await ragPipeline.RetrieveContextAsync(
            request.Query,
            collectionName,
            request.MaxResults,
            request.MinScore);

        if (!result.Success)
        {
            return Results.BadRequest(new { error = result.Error });
        }

        return Results.Ok(new
        {
            result.Query,
            result.Contexts,
            contextCount = result.Contexts.Count,
            message = result.Contexts.Count > 0 
                ? $"Retrieved {result.Contexts.Count} relevant contexts" 
                : "No relevant contexts found"
        });
    }
}

/// <summary>
/// Request model for document ingestion
/// </summary>
public class IngestDocumentRequest
{
    public string Content { get; set; } = string.Empty;
    public Dictionary<string, object>? Metadata { get; set; }
    public int ChunkSize { get; set; } = 500;
    public int ChunkOverlap { get; set; } = 50;
}

/// <summary>
/// Request model for context retrieval
/// </summary>
public class RetrieveContextRequest
{
    public string Query { get; set; } = string.Empty;
    public int MaxResults { get; set; } = 5;
    public float MinScore { get; set; } = 0.7f;
}
