using Microsoft.AspNetCore.Authorization;

namespace AgentTool.Api.Middleware;

/// <summary>
/// Authorization requirement for role-based access
/// </summary>
public class RoleRequirement : IAuthorizationRequirement
{
    public string[] RequiredRoles { get; }

    public RoleRequirement(params string[] roles)
    {
        RequiredRoles = roles;
    }
}

/// <summary>
/// Authorization handler for role-based access
/// </summary>
public class RoleAuthorizationHandler : AuthorizationHandler<RoleRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        RoleRequirement requirement)
    {
        var userRoleClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

        if (string.IsNullOrEmpty(userRoleClaim))
        {
            context.Fail();
            return Task.CompletedTask;
        }

        // Check if user has any of the required roles
        if (requirement.RequiredRoles.Length == 0 || 
            requirement.RequiredRoles.Contains(userRoleClaim))
        {
            context.Succeed(requirement);
        }
        else
        {
            context.Fail();
        }

        return Task.CompletedTask;
    }
}
