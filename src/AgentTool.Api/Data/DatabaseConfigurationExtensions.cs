using Microsoft.EntityFrameworkCore;
using AgentTool.Core.Configuration;

namespace AgentTool.Api.Data;

/// <summary>
/// Extension methods for database configuration
/// </summary>
public static class DatabaseConfigurationExtensions
{
    /// <summary>
    /// Configure database provider based on settings
    /// </summary>
    public static IServiceCollection AddDatabaseProvider(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var dbSettings = configuration.GetSection("Database").Get<DatabaseSettings>() 
            ?? new DatabaseSettings();

        services.AddDbContext<AppDbContext>(options =>
        {
            switch (dbSettings.Provider)
            {
                case DatabaseProvider.PostgreSQL:
                    options.UseNpgsql(dbSettings.ConnectionString);
                    break;

                case DatabaseProvider.SqlServer:
                    options.UseSqlServer(dbSettings.ConnectionString);
                    break;

                case DatabaseProvider.MySql:
                    options.UseMySql(
                        dbSettings.ConnectionString,
                        ServerVersion.AutoDetect(dbSettings.ConnectionString));
                    break;

                case DatabaseProvider.Oracle:
                    options.UseOracle(dbSettings.ConnectionString);
                    break;

                case DatabaseProvider.SQLite:
                    options.UseSqlite(dbSettings.ConnectionString);
                    break;

                default:
                    throw new NotSupportedException(
                        $"Database provider {dbSettings.Provider} is not supported");
            }
        });

        return services;
    }

    /// <summary>
    /// Apply pending migrations
    /// </summary>
    public static async Task ApplyMigrationsAsync(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<AppDbContext>>();

        try
        {
            var pendingMigrations = await context.Database.GetPendingMigrationsAsync();
            
            if (pendingMigrations.Any())
            {
                logger.LogInformation("Applying {Count} pending migrations", 
                    pendingMigrations.Count());
                
                await context.Database.MigrateAsync();
                
                logger.LogInformation("Migrations applied successfully");
            }
            else
            {
                logger.LogInformation("No pending migrations");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to apply migrations");
            throw;
        }
    }

    /// <summary>
    /// Seed initial data
    /// </summary>
    public static async Task SeedDataAsync(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<AppDbContext>>();

        try
        {
            // Seed default admin user if no admin exists
            if (!await context.Users.AnyAsync(u => u.Role == AgentTool.Core.Models.UserRole.Admin))
            {
                var passwordHasher = scope.ServiceProvider.GetRequiredService<Auth.PasswordHasher>();
                
                var admin = new AgentTool.Core.Models.User
                {
                    Id = Guid.NewGuid().ToString(),
                    Email = "admin@agenttool.local",
                    DisplayName = "Administrator",
                    PasswordHash = passwordHasher.HashPassword("admin123"), // TODO: Change in production
                    Role = AgentTool.Core.Models.UserRole.Admin,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                context.Users.Add(admin);
                await context.SaveChangesAsync();

                logger.LogInformation("Default admin user created: {Email}", admin.Email);
            }

            // Seed default LLM provider if none exists
            if (!await context.LlmProviders.AnyAsync())
            {
                var defaultProvider = new AgentTool.Core.Models.LlmProvider
                {
                    Id = Guid.NewGuid().ToString(),
                    Name = "ollama-local",
                    Type = AgentTool.Core.Models.LlmProviderType.Ollama,
                    Endpoint = "http://localhost:11434",
                    DefaultModel = "llama3.1:8b",
                    IsEnabled = true,
                    IsDefault = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                context.LlmProviders.Add(defaultProvider);
                await context.SaveChangesAsync();

                logger.LogInformation("Default LLM provider created: {Name}", defaultProvider.Name);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to seed data");
            throw;
        }
    }
}
