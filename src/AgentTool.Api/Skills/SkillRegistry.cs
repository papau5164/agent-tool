using AgentTool.Core.Models;
using System.Collections.Concurrent;

namespace AgentTool.Api.Skills;

/// <summary>
/// Registry for managing loaded skills with hot reload capability
/// </summary>
public class SkillRegistry
{
    private readonly SkillLoader _loader;
    private readonly ILogger<SkillRegistry> _logger;
    private readonly ConcurrentDictionary<string, SkillDefinition> _skills = new();
    private readonly ConcurrentDictionary<string, string> _skillFilePaths = new();
    private FileSystemWatcher? _watcher;
    private string? _watchedDirectory;

    public SkillRegistry(SkillLoader loader, ILogger<SkillRegistry> logger)
    {
        _loader = loader;
        _logger = logger;
    }

    /// <summary>
    /// Get all registered skills
    /// </summary>
    public IReadOnlyCollection<SkillDefinition> GetAllSkills()
    {
        return _skills.Values.Where(s => s.Metadata.Enabled).ToList();
    }

    /// <summary>
    /// Get a skill by ID
    /// </summary>
    public SkillDefinition? GetSkill(string skillId)
    {
        return _skills.TryGetValue(skillId, out var skill) && skill.Metadata.Enabled ? skill : null;
    }

    /// <summary>
    /// Register a skill definition
    /// </summary>
    public bool RegisterSkill(SkillDefinition skill)
    {
        if (!_loader.Validate(skill, out var errors))
        {
            _logger.LogWarning("Cannot register invalid skill {SkillId}: {Errors}", 
                skill.Metadata.Id, string.Join(", ", errors));
            return false;
        }

        _skills[skill.Metadata.Id] = skill;
        _logger.LogInformation("Registered skill {SkillId} v{Version}", 
            skill.Metadata.Id, skill.Metadata.Version);
        return true;
    }

    /// <summary>
    /// Unregister a skill
    /// </summary>
    public bool UnregisterSkill(string skillId)
    {
        if (_skills.TryRemove(skillId, out _))
        {
            _logger.LogInformation("Unregistered skill {SkillId}", skillId);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Load skills from a directory and optionally watch for changes
    /// </summary>
    public void LoadSkillsFromDirectory(string directoryPath, bool watchForChanges = true)
    {
        var skills = _loader.LoadFromDirectory(directoryPath);
        
        foreach (var skill in skills)
        {
            RegisterSkill(skill);
        }

        if (watchForChanges)
        {
            StartWatching(directoryPath);
        }
    }

    /// <summary>
    /// Reload a specific skill from its file
    /// </summary>
    public bool ReloadSkill(string skillId)
    {
        if (!_skillFilePaths.TryGetValue(skillId, out var filePath))
        {
            _logger.LogWarning("Cannot reload skill {SkillId}: file path not tracked", skillId);
            return false;
        }

        var skill = _loader.LoadFromFile(filePath);
        if (skill != null)
        {
            return RegisterSkill(skill);
        }

        return false;
    }

    /// <summary>
    /// Find skills matching a user message
    /// </summary>
    public List<SkillDefinition> FindMatchingSkills(string userMessage)
    {
        var matchingSkills = new List<SkillDefinition>();
        var messageLower = userMessage.ToLowerInvariant();

        foreach (var skill in GetAllSkills())
        {
            if (skill.Triggers == null)
                continue;

            // Check keywords
            if (skill.Triggers.Keywords.Any(keyword => 
                messageLower.Contains(keyword.ToLowerInvariant())))
            {
                matchingSkills.Add(skill);
                continue;
            }

            // Check intent patterns (simple substring match for now)
            if (skill.Triggers.IntentPatterns.Any(pattern => 
                messageLower.Contains(pattern.ToLowerInvariant())))
            {
                matchingSkills.Add(skill);
                continue;
            }
        }

        _logger.LogDebug("Found {Count} matching skills for message", matchingSkills.Count);
        return matchingSkills;
    }

    private void StartWatching(string directoryPath)
    {
        if (_watcher != null)
        {
            _watcher.Dispose();
        }

        _watchedDirectory = directoryPath;
        _watcher = new FileSystemWatcher(directoryPath)
        {
            Filter = "*.yaml",
            IncludeSubdirectories = true,
            EnableRaisingEvents = true
        };

        _watcher.Changed += OnSkillFileChanged;
        _watcher.Created += OnSkillFileChanged;
        _watcher.Deleted += OnSkillFileDeleted;

        _logger.LogInformation("Started watching {DirectoryPath} for skill changes", directoryPath);
    }

    private void OnSkillFileChanged(object sender, FileSystemEventArgs e)
    {
        _logger.LogInformation("Skill file changed: {FilePath}", e.FullPath);
        
        try
        {
            var skill = _loader.LoadFromFile(e.FullPath);
            if (skill != null)
            {
                RegisterSkill(skill);
                _skillFilePaths[skill.Metadata.Id] = e.FullPath;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reload skill from {FilePath}", e.FullPath);
        }
    }

    private void OnSkillFileDeleted(object sender, FileSystemEventArgs e)
    {
        _logger.LogInformation("Skill file deleted: {FilePath}", e.FullPath);
        
        var skillId = _skillFilePaths
            .FirstOrDefault(kvp => kvp.Value == e.FullPath).Key;

        if (!string.IsNullOrEmpty(skillId))
        {
            UnregisterSkill(skillId);
            _skillFilePaths.TryRemove(skillId, out _);
        }
    }

    public void Dispose()
    {
        _watcher?.Dispose();
    }
}
