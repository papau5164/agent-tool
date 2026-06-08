using AgentTool.Api.Skills;
using AgentTool.Core.Models;
using Microsoft.AspNetCore.Mvc;

namespace AgentTool.Api.Endpoints;

/// <summary>
/// Endpoints for skill management
/// </summary>
public static class SkillEndpoints
{
    public static void MapSkillEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/skills")
            .WithTags("Skills");

        group.MapGet("/", GetAllSkills)
            .WithName("GetAllSkills")
            .WithDescription("Get all registered skills");

        group.MapGet("/{skillId}", GetSkill)
            .WithName("GetSkill")
            .WithDescription("Get a specific skill by ID");

        group.MapPost("/", RegisterSkill)
            .WithName("RegisterSkill")
            .WithDescription("Register a new skill");

        group.MapDelete("/{skillId}", UnregisterSkill)
            .WithName("UnregisterSkill")
            .WithDescription("Unregister a skill");

        group.MapPost("/reload", ReloadSkills)
            .WithName("ReloadSkills")
            .WithDescription("Reload all skills from disk");
    }

    private static IResult GetAllSkills(SkillRegistry registry)
    {
        var skills = registry.GetAllSkills();
        return Results.Ok(skills);
    }

    private static IResult GetSkill(string skillId, SkillRegistry registry)
    {
        var skill = registry.GetSkill(skillId);
        
        if (skill == null)
        {
            return Results.NotFound(new { error = $"Skill '{skillId}' not found" });
        }

        return Results.Ok(skill);
    }

    private static async Task<IResult> RegisterSkill(
        [FromBody] SkillDefinition skill,
        SkillRegistry registry)
    {
        if (skill == null || string.IsNullOrEmpty(skill.Metadata.Id))
        {
            return Results.BadRequest(new { error = "Invalid skill definition" });
        }

        var success = registry.RegisterSkill(skill);
        
        if (!success)
        {
            return Results.BadRequest(new { error = "Failed to register skill" });
        }

        return Results.Created($"/api/skills/{skill.Metadata.Id}", skill);
    }

    private static IResult UnregisterSkill(string skillId, SkillRegistry registry)
    {
        var success = registry.UnregisterSkill(skillId);
        
        if (!success)
        {
            return Results.NotFound(new { error = $"Skill '{skillId}' not found" });
        }

        return Results.NoContent();
    }

    private static IResult ReloadSkills(SkillRegistry registry, IConfiguration config)
    {
        var skillsPath = config.GetValue<string>("Skills:Path") ?? "./skills";
        
        try
        {
            registry.LoadSkillsFromDirectory(skillsPath, watchForChanges: true);
            return Results.Ok(new { message = "Skills reloaded successfully" });
        }
        catch (Exception ex)
        {
            return Results.StatusCode(500);
        }
    }
}
