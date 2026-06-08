namespace AgentTool.Api.Endpoints;

/// <summary>
/// Health check endpoints
/// </summary>
public static class HealthEndpoints
{
    public static void MapHealthEndpoints(this WebApplication app)
    {
        app.MapGet("/api/health", GetHealthStatus)
            .AllowAnonymous();

        app.MapGet("/api/health/ready", GetReadinessStatus)
            .AllowAnonymous();

        app.MapGet("/api/health/live", GetLivenessStatus)
            .AllowAnonymous();
    }

    private static IResult GetHealthStatus()
    {
        var health = new
        {
            status = "healthy",
            timestamp = DateTime.UtcNow,
            version = GetVersion(),
            environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"
        };

        return Results.Ok(health);
    }

    private static IResult GetReadinessStatus()
    {
        // TODO: Check database connectivity, cache availability, etc.
        var readiness = new
        {
            status = "ready",
            timestamp = DateTime.UtcNow,
            checks = new
            {
                database = "healthy",
                cache = "healthy",
                llmProviders = "healthy"
            }
        };

        return Results.Ok(readiness);
    }

    private static IResult GetLivenessStatus()
    {
        return Results.Ok(new { status = "alive", timestamp = DateTime.UtcNow });
    }

    private static string GetVersion()
    {
        var assembly = typeof(HealthEndpoints).Assembly;
        var version = assembly.GetName().Version;
        return version?.ToString() ?? "1.0.0";
    }
}
