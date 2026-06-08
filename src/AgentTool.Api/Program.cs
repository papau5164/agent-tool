using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using AgentTool.Api.Auth;
using AgentTool.Api.Data;
using AgentTool.Api.Endpoints;
using AgentTool.Api.Llm;
using AgentTool.Api.Middleware;
using AgentTool.Api.Services;
using AgentTool.Api.Skills;
using AgentTool.Core.Configuration;

var builder = WebApplication.CreateBuilder(args);

// Add configuration
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));
builder.Services.Configure<DatabaseSettings>(builder.Configuration.GetSection("Database"));
builder.Services.Configure<ChatMemorySettings>(builder.Configuration.GetSection("ChatMemory"));
builder.Services.Configure<LlmProviderSettings>(builder.Configuration.GetSection("LlmProvider"));
builder.Services.Configure<ValkeySettings>(builder.Configuration.GetSection("Valkey"));
builder.Services.Configure<QdrantSettings>(builder.Configuration.GetSection("Qdrant"));

var jwtSettings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>() ?? new JwtSettings();

// Add database
builder.Services.AddDatabaseProvider(builder.Configuration);

// Add authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = jwtSettings.ValidateIssuer,
        ValidIssuer = jwtSettings.Issuer,
        ValidateAudience = jwtSettings.ValidateAudience,
        ValidAudience = jwtSettings.Audience,
        ValidateLifetime = jwtSettings.ValidateLifetime,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

// Add services
builder.Services.AddSingleton<PasswordHasher>();
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddScoped<AuthService>();

// Add LLM services
builder.Services.AddSingleton<ChatClientFactory>();
builder.Services.AddSingleton<LlmProviderService>();
builder.Services.AddSingleton<ModelDiscoveryService>();

// Add Session and Context services
builder.Services.AddScoped<SessionManager>();
builder.Services.AddSingleton<ValkeySessionCache>();
builder.Services.AddSingleton<ContextAssemblyEngine>();
builder.Services.AddSingleton<CompactionPipeline>();
builder.Services.AddScoped<MemoryWriter>();

// Add Skill and RAG services
builder.Services.AddSingleton<SkillLoader>();
builder.Services.AddSingleton<SkillRegistry>();
builder.Services.AddSingleton<ToolExecutor>();
builder.Services.AddSingleton<McpClient>();
builder.Services.AddScoped<AgentOrchestrator>();
builder.Services.AddScoped<DocumentIngestionService>();
builder.Services.AddScoped<RagPipeline>();

builder.Services.AddHttpClient();

// Add OpenAPI
builder.Services.AddOpenApi();

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure middleware pipeline
app.UseMiddleware<ErrorHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

app.UseMiddleware<RbacMiddleware>();

// Configure rate limiting
var rateLimitOptions = new RateLimitOptions
{
    MaxRequests = 100,
    Window = TimeSpan.FromMinutes(1)
};
app.UseMiddleware<RateLimitMiddleware>(rateLimitOptions);

// Map endpoints
app.MapAuthEndpoints();
app.MapModelsEndpoints();
app.MapHealthEndpoints();
app.MapChatEndpoints();
app.MapSkillEndpoints();
app.MapRagEndpoints();

// Load skills from disk
var skillsPath = builder.Configuration.GetValue<string>("Skills:Path") ?? "./skills";
var skillRegistry = app.Services.GetRequiredService<SkillRegistry>();
skillRegistry.LoadSkillsFromDirectory(skillsPath, watchForChanges: true);

// Apply migrations and seed data
await app.Services.ApplyMigrationsAsync();
await app.Services.SeedDataAsync();

app.Run();
