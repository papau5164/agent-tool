using AgentTool.Api.Auth;
using AgentTool.Api.Middleware;

namespace AgentTool.Api.Endpoints;

/// <summary>
/// Authentication endpoints
/// </summary>
public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        var authGroup = app.MapGroup("/api/auth");

        authGroup.MapPost("/register", RegisterAsync)
            .AllowAnonymous();

        authGroup.MapPost("/login", LoginAsync)
            .AllowAnonymous();

        authGroup.MapPost("/refresh", RefreshTokenAsync)
            .AllowAnonymous();

        authGroup.MapPost("/change-password", ChangePasswordAsync)
            .RequireAuthorization();
    }

    private static async Task<IResult> RegisterAsync(
        RegisterRequest request,
        AuthService authService)
    {
        var response = await authService.RegisterAsync(request);
        
        if (response == null)
            return Results.BadRequest(new { error = "Registration failed. Email may already exist." });

        return Results.Ok(response);
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        AuthService authService)
    {
        var response = await authService.LoginAsync(request);
        
        if (response == null)
            return Results.Unauthorized();

        return Results.Ok(response);
    }

    private static async Task<IResult> RefreshTokenAsync(
        RefreshTokenRequest request,
        AuthService authService)
    {
        var response = await authService.RefreshTokenAsync(request);
        
        if (response == null)
            return Results.Unauthorized();

        return Results.Ok(response);
    }

    private static async Task<IResult> ChangePasswordAsync(
        ChangePasswordRequest request,
        AuthService authService,
        HttpContext httpContext)
    {
        var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        
        if (string.IsNullOrEmpty(userId))
            return Results.Unauthorized();

        var success = await authService.ChangePasswordAsync(userId, request);
        
        if (!success)
            return Results.BadRequest(new { error = "Password change failed. Current password may be incorrect." });

        return Results.Ok(new { message = "Password changed successfully" });
    }
}
