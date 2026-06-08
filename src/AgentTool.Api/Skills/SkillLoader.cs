using AgentTool.Core.Models;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace AgentTool.Api.Skills;

/// <summary>
/// Service for loading skill definitions from YAML files
/// </summary>
public class SkillLoader
{
    private readonly ILogger<SkillLoader> _logger;
    private readonly IDeserializer _deserializer;

    public SkillLoader(ILogger<SkillLoader> logger)
    {
        _logger = logger;
        _deserializer = new DeserializerBuilder()
            .WithNamingConvention(UnderscoredNamingConvention.Instance)
            .IgnoreUnmatchedProperties()
            .Build();
    }

    /// <summary>
    /// Load a single skill definition from a YAML file
    /// </summary>
    public SkillDefinition? LoadFromFile(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
            {
                _logger.LogWarning("Skill file not found: {FilePath}", filePath);
                return null;
            }

            var yaml = File.ReadAllText(filePath);
            var skill = _deserializer.Deserialize<SkillDefinition>(yaml);

            if (skill?.Metadata == null || string.IsNullOrEmpty(skill.Metadata.Id))
            {
                _logger.LogWarning("Invalid skill definition in {FilePath}: missing metadata.id", filePath);
                return null;
            }

            _logger.LogInformation("Loaded skill {SkillId} from {FilePath}", skill.Metadata.Id, filePath);
            return skill;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load skill from {FilePath}", filePath);
            return null;
        }
    }

    /// <summary>
    /// Load all skill definitions from a directory
    /// </summary>
    public List<SkillDefinition> LoadFromDirectory(string directoryPath)
    {
        var skills = new List<SkillDefinition>();

        if (!Directory.Exists(directoryPath))
        {
            _logger.LogWarning("Skills directory not found: {DirectoryPath}", directoryPath);
            return skills;
        }

        var yamlFiles = Directory.GetFiles(directoryPath, "*.yaml", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(directoryPath, "*.yml", SearchOption.AllDirectories));

        foreach (var file in yamlFiles)
        {
            var skill = LoadFromFile(file);
            if (skill != null)
            {
                skills.Add(skill);
            }
        }

        _logger.LogInformation("Loaded {Count} skills from {DirectoryPath}", skills.Count, directoryPath);
        return skills;
    }

    /// <summary>
    /// Validate a skill definition
    /// </summary>
    public bool Validate(SkillDefinition skill, out List<string> errors)
    {
        errors = new List<string>();

        if (string.IsNullOrEmpty(skill.Metadata.Id))
        {
            errors.Add("Skill metadata.id is required");
        }

        if (string.IsNullOrEmpty(skill.Metadata.Name))
        {
            errors.Add("Skill metadata.name is required");
        }

        if (string.IsNullOrEmpty(skill.Prompts.System))
        {
            errors.Add("Skill prompts.system is required");
        }

        if (skill.Tools.Count == 0)
        {
            _logger.LogWarning("Skill {SkillId} has no tools defined", skill.Metadata.Id);
        }

        foreach (var tool in skill.Tools)
        {
            if (string.IsNullOrEmpty(tool.Id))
            {
                errors.Add($"Tool id is required for tool in skill {skill.Metadata.Id}");
            }

            if (string.IsNullOrEmpty(tool.Type))
            {
                errors.Add($"Tool type is required for tool {tool.Id} in skill {skill.Metadata.Id}");
            }
        }

        if (errors.Count > 0)
        {
            _logger.LogWarning("Skill {SkillId} validation failed with {ErrorCount} errors", 
                skill.Metadata.Id, errors.Count);
            return false;
        }

        return true;
    }
}
