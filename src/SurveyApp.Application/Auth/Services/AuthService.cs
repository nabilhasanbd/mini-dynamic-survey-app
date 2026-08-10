using FluentValidation;
using Microsoft.Extensions.Logging;
using SurveyApp.Application.Auth.DTOs;
using SurveyApp.Application.Auth.Interfaces;
using SurveyApp.Application.Auth.Validators;
using SurveyApp.Application.Common.Exceptions;
using SurveyApp.Application.Common.Interfaces;
using SurveyApp.Application.Common.Validation;
using SurveyApp.Domain.Constants;
using SurveyApp.Domain.Entities;

namespace SurveyApp.Application.Auth.Services;

public sealed class AuthService : IAuthService
{
    private readonly IIdentityService _identity;
    private readonly IJwtTokenService _jwt;
    private readonly IRefreshTokenService _refresh;
    private readonly ICurrentUserService _current;
    private readonly ILogger<AuthService> _logger;
    private readonly IValidator<RegisterRequest> _registerValidator;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IValidator<RefreshTokenRequest> _refreshValidator;
    private readonly IValidator<LogoutRequest> _logoutValidator;

    public AuthService(
        IIdentityService identity,
        IJwtTokenService jwt,
        IRefreshTokenService refresh,
        ICurrentUserService current,
        ILogger<AuthService> logger,
        IValidator<RegisterRequest> registerValidator,
        IValidator<LoginRequest> loginValidator,
        IValidator<RefreshTokenRequest> refreshValidator,
        IValidator<LogoutRequest> logoutValidator)
    {
        _identity = identity;
        _jwt = jwt;
        _refresh = refresh;
        _current = current;
        _logger = logger;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _refreshValidator = refreshValidator;
        _logoutValidator = logoutValidator;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        await ValidationHelper.ValidateAsync(_registerValidator, request, ct);

        var existing = await _identity.FindByEmailAsync(request.Email, ct);
        if (existing is not null)
        {
            throw new ConflictException("Email is already registered.");
        }

        var user = new ApplicationUser
        {
            Email = request.Email,
            UserName = request.Email,
            FullName = request.FullName,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var created = await _identity.CreateUserAsync(user, request.Password, ct);
        await _identity.AssignRoleAsync(created, Roles.SurveyCreator, ct);

        var roles = new List<string> { Roles.SurveyCreator };
        _logger.LogInformation("User registered: {Email}", request.Email);

        return await BuildAuthResponseAsync(created, roles, ct: ct);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        await ValidationHelper.ValidateAsync(_loginValidator, request, ct);

        const string invalidCredentials = "Invalid email or password.";

        var user = await _identity.FindByEmailAsync(request.Email, ct);
        if (user is null)
        {
            _logger.LogWarning("Login failed: unknown email {Email}", request.Email);
            throw new UnauthorizedException(invalidCredentials);
        }

        if (!user.IsActive)
        {
            _logger.LogWarning("Login failed: account deactivated for {Email}", request.Email);
            throw new UnauthorizedException("Your account has been deactivated.");
        }

        var valid = await _identity.CheckPasswordAsync(user, request.Password, ct);
        if (!valid)
        {
            _logger.LogWarning("Login failed: invalid password for {Email}", request.Email);
            throw new UnauthorizedException(invalidCredentials);
        }

        var roles = await _identity.GetRolesAsync(user, ct);
        _logger.LogInformation("User {UserId} logged in successfully.", user.Id);

        return await BuildAuthResponseAsync(user, roles, ct: ct);
    }

    public async Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request, CancellationToken ct)
    {
        await ValidationHelper.ValidateAsync(_refreshValidator, request, ct);

        var result = await _refresh.ValidateAndRotateAsync(request.RefreshToken, _current.IpAddress, ct);
        if (!result.Success || result.NewToken is null || result.UserId is null)
        {
            throw new UnauthorizedException(result.ErrorMessage ?? "Invalid refresh token.");
        }

        var user = await _identity.FindByIdAsync(result.UserId, ct);
        if (user is null || !user.IsActive)
        {
            throw new UnauthorizedException("Invalid refresh token.");
        }

        var roles = await _identity.GetRolesAsync(user, ct);
        return await BuildAuthResponseAsync(user, roles, result.NewToken, ct);
    }

    public async Task LogoutAsync(LogoutRequest request, CancellationToken ct)
    {
        await ValidationHelper.ValidateAsync(_logoutValidator, request, ct);
        await _refresh.RevokeAsync(request.RefreshToken, "User logged out.", ct);
        _logger.LogInformation("Refresh token revoked on logout.");
    }

    private async Task<AuthResponse> BuildAuthResponseAsync(
        ApplicationUser user,
        IList<string> roles,
        RefreshTokenInfo? existingRefresh = null,
        CancellationToken ct = default)
    {
        var (token, expiresAt) = await _jwt.GenerateAccessTokenAsync(user, roles, ct);
        var refresh = existingRefresh ?? await _refresh.IssueAsync(user.Id, _current.IpAddress, ct);

        return new AuthResponse
        {
            AccessToken = token,
            RefreshToken = refresh.Token,
            ExpiresIn = Math.Max(1, (int)(expiresAt - DateTime.UtcNow).TotalSeconds),
            User = new UserDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Role = roles.FirstOrDefault() ?? string.Empty,
                CreatedAt = user.CreatedAt
            }
        };
    }
}
