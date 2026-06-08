using AgentTool.Core.Configuration;
using AgentTool.Core.Models;

namespace AgentTool.Api.Auth;

/// <summary>
/// Service for handling authentication operations
/// </summary>
public class AuthService
{
    private readonly JwtTokenService _tokenService;
    private readonly PasswordHasher _passwordHasher;
    private readonly JwtSettings _jwtSettings;
    private readonly Dictionary<string, User> _users = new(); // TODO: Replace with database
    private readonly Dictionary<string, string> _refreshTokens = new(); // TODO: Replace with database
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        JwtTokenService tokenService,
        PasswordHasher passwordHasher,
        JwtSettings jwtSettings,
        ILogger<AuthService> logger)
    {
        _tokenService = tokenService;
        _passwordHasher = passwordHasher;
        _jwtSettings = jwtSettings;
        _logger = logger;
    }

    /// <summary>
    /// Register a new user
    /// </summary>
    public async Task<AuthResponse?> RegisterAsync(RegisterRequest request)
    {
        // Check if user already exists
        if (_users.Values.Any(u => u.Email == request.Email))
        {
            _logger.LogWarning("Registration failed: Email {Email} already exists", request.Email);
            return null;
        }

        // Create new user
        var user = new User
        {
            Id = Guid.NewGuid().ToString(),
            Email = request.Email,
            DisplayName = request.DisplayName,
            PasswordHash = _passwordHasher.HashPassword(request.Password),
            Role = UserRole.User,
            CreatedAt = DateTime.UtcNow
        };

        _users[user.Id] = user;

        // Generate tokens
        var accessToken = _tokenService.GenerateAccessToken(user);
        var refreshToken = _tokenService.GenerateRefreshToken();

        _refreshTokens[refreshToken] = user.Id;

        _logger.LogInformation("User registered: {UserId} ({Email})", user.Id, user.Email);

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = _jwtSettings.AccessTokenExpirationMinutes * 60,
            User = new UserInfo
            {
                Id = user.Id,
                Email = user.Email,
                DisplayName = user.DisplayName,
                Role = user.Role.ToString()
            }
        };
    }

    /// <summary>
    /// Login a user
    /// </summary>
    public async Task<AuthResponse?> LoginAsync(LoginRequest request)
    {
        var user = _users.Values.FirstOrDefault(u => u.Email == request.Email);

        if (user == null || !user.IsActive)
        {
            _logger.LogWarning("Login failed: User not found or inactive: {Email}", request.Email);
            return null;
        }

        if (!_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            _logger.LogWarning("Login failed: Invalid password for user: {Email}", request.Email);
            return null;
        }

        // Update last login
        user.LastLoginAt = DateTime.UtcNow;

        // Generate tokens
        var accessToken = _tokenService.GenerateAccessToken(user);
        var refreshToken = _tokenService.GenerateRefreshToken();

        _refreshTokens[refreshToken] = user.Id;

        _logger.LogInformation("User logged in: {UserId} ({Email})", user.Id, user.Email);

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = _jwtSettings.AccessTokenExpirationMinutes * 60,
            User = new UserInfo
            {
                Id = user.Id,
                Email = user.Email,
                DisplayName = user.DisplayName,
                Role = user.Role.ToString()
            }
        };
    }

    /// <summary>
    /// Refresh access token
    /// </summary>
    public async Task<AuthResponse?> RefreshTokenAsync(RefreshTokenRequest request)
    {
        if (!_refreshTokens.TryGetValue(request.RefreshToken, out var userId))
        {
            _logger.LogWarning("Refresh token failed: Invalid refresh token");
            return null;
        }

        if (!_users.TryGetValue(userId, out var user) || !user.IsActive)
        {
            _logger.LogWarning("Refresh token failed: User not found or inactive");
            return null;
        }

        // Remove old refresh token
        _refreshTokens.Remove(request.RefreshToken);

        // Generate new tokens
        var accessToken = _tokenService.GenerateAccessToken(user);
        var refreshToken = _tokenService.GenerateRefreshToken();

        _refreshTokens[refreshToken] = user.Id;

        _logger.LogInformation("Token refreshed for user: {UserId}", user.Id);

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = _jwtSettings.AccessTokenExpirationMinutes * 60,
            User = new UserInfo
            {
                Id = user.Id,
                Email = user.Email,
                DisplayName = user.DisplayName,
                Role = user.Role.ToString()
            }
        };
    }

    /// <summary>
    /// Change user password
    /// </summary>
    public async Task<bool> ChangePasswordAsync(string userId, ChangePasswordRequest request)
    {
        if (!_users.TryGetValue(userId, out var user))
            return false;

        if (!_passwordHasher.VerifyPassword(request.CurrentPassword, user.PasswordHash))
        {
            _logger.LogWarning("Password change failed: Invalid current password for user: {UserId}", userId);
            return false;
        }

        user.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);
        _logger.LogInformation("Password changed for user: {UserId}", userId);

        return true;
    }

    /// <summary>
    /// Get user by ID
    /// </summary>
    public User? GetUser(string userId)
    {
        return _users.TryGetValue(userId, out var user) ? user : null;
    }

    /// <summary>
    /// Get all users
    /// </summary>
    public IReadOnlyList<User> GetAllUsers()
    {
        return _users.Values.ToList();
    }

    /// <summary>
    /// Update user role
    /// </summary>
    public bool UpdateUserRole(string userId, UserRole role)
    {
        if (!_users.TryGetValue(userId, out var user))
            return false;

        user.Role = role;
        _logger.LogInformation("User role updated: {UserId} -> {Role}", userId, role);

        return true;
    }

    /// <summary>
    /// Deactivate user
    /// </summary>
    public bool DeactivateUser(string userId)
    {
        if (!_users.TryGetValue(userId, out var user))
            return false;

        user.IsActive = false;
        _logger.LogInformation("User deactivated: {UserId}", userId);

        return true;
    }
}
