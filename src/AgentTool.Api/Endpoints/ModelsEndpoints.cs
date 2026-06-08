using AgentTool.Api.Llm;
using AgentTool.Api.Middleware;
using AgentTool.Core.Models;

namespace AgentTool.Api.Endpoints;

/// <summary>
/// LLM model discovery endpoints
/// </summary>
public static class ModelsEndpoints
{
    public static void MapModelsEndpoints(this WebApplication app)
    {
        var modelsGroup = app.MapGroup("/api/models");

        modelsGroup.MapGet("/", ListAllModelsAsync)
            .RequireAuthorization();

        modelsGroup.MapGet("/{providerName}", ListModelsByProviderAsync)
            .RequireAuthorization();

        modelsGroup.MapGet("/{providerName}/{modelId}", GetModelAsync)
            .RequireAuthorization();
    }

    private static async Task<IResult> ListAllModelsAsync(
        ModelDiscoveryService discoveryService,
        bool? forceRefresh)
    {
        var models = await discoveryService.ListAllModelsAsync(forceRefresh ?? false);
        return Results.Ok(models);
    }

    private static async Task<IResult> ListModelsByProviderAsync(
        string providerName,
        ModelDiscoveryService discoveryService,
        bool? forceRefresh)
    {
        try
        {
            var models = await discoveryService.ListModelsAsync(providerName, forceRefresh ?? false);
            return Results.Ok(models);
        }
        catch (KeyNotFoundException)
        {
            return Results.NotFound(new { error = $"Provider '{providerName}' not found" });
        }
    }

    private static async Task<IResult> GetModelAsync(
        string providerName,
        string modelId,
        ModelDiscoveryService discoveryService)
    {
        var model = await discoveryService.GetModelAsync(modelId);
        
        if (model == null)
            return Results.NotFound(new { error = $"Model '{modelId}' not found" });

        return Results.Ok(model);
    }
}
