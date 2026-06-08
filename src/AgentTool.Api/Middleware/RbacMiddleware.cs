using System.Security.Claims;
using AgentTool.Core.Models;

namespace AgentTool.Api.Middleware;

/// <summary>
/// Middleware for role-based access control
/// </summary>
public class RbacMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RbacMiddleware> _logger;

    public RbacMiddleware(RequestDelegate next, ILogger<RbacMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Check if endpoint has RequireRole metadata
        var endpoint = context.GetEndpoint();
        var requireRoleAttribute = endpoint?.Metadata.GetMetadata<RequireRoleAttribute>();

        if (requireRoleAttribute != null)
        {
            var user = context.User;

            if (user?.Identity?.IsAuthenticated != true)
            {
                _logger.LogWarning("Unauthorized access attempt to {Path}", context.Request.Path);
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { error = "Authentication required" });
                return;
            }

            var userRoleClaim = user.FindFirst(ClaimTypes.Role)?.Value;
            
            if (string.IsNullOrEmpty(userRoleClaim) || 
                !Enum.TryParse<UserRole>(userRoleClaim, out var userRole))
            {
                _logger.LogWarning("Invalid role claim for user accessing {Path}", context.Request.Path);
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new { error = "Invalid role" });
                return;
            }

            // Check if user has required role or higher
            if (!HasRequiredRole(userRole, requireRoleAttribute.RequiredRoles))
            {
                _logger.LogWarning(
                    "User with role {UserRole} attempted to access {Path} requiring roles: {RequiredRoles}",
                    userRole,
                    context.Request.Path,
                    string.Join(", ", requireRoleAttribute.RequiredRoles));
                
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new { error = "Insufficient permissions" });
                return;
            }

            _logger.LogDebug(
                "User with role {UserRole} authorized to access {Path}",
                userRole,
                context.Request.Path);
        }

        await _next(context);
    }

    private bool HasRequiredRole(UserRole userRole, UserRole[] requiredRoles)
    {
        // If no specific roles required, just being authenticated is enough
        if (requiredRoles.Length == 0)
            return true;

        // Check if user has any of the required roles
        foreach (var requiredRole in requiredRoles)
        {
            // User role hierarchy: higher roles include lower roles
            if ((int)userRole >= (int)requiredRole)
                return true;
        }

        return false;
    }
}

/// <summary>
/// Attribute to specify required roles for an endpoint
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
public class RequireRoleAttribute : Attribute
{
    public UserRole[] RequiredRoles { get; }

    public RequireRoleAttribute(params UserRole[] roles)
    {
        RequiredRoles = roles;
    }

    public RequireRoleAttribute(params string[] roleNames)
    {
        RequiredRoles = roleNames
            .Select(name => Enum.TryParse<UserRole>(name, out var role) ? role : UserRole.User)
            .ToArray();
    }
}
