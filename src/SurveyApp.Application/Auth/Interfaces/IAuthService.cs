using SurveyApp.Application.Auth.DTOs;
using SurveyApp.Domain.Entities;

namespace SurveyApp.Application.Auth.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct);

    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct);

    Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request, CancellationToken ct);

    Task LogoutAsync(LogoutRequest request, CancellationToken ct);
}

public interface IJwtTokenService
{
    Task<(string Token, DateTime ExpiresAtUtc)> GenerateAccessTokenAsync(
        ApplicationUser user, IList<string> roles, CancellationToken ct);
}

public interface IRefreshTokenService
{
    Task<RefreshTokenInfo> IssueAsync(string userId, string? createdByIp, CancellationToken ct);

    Task<RefreshTokenValidationResult> ValidateAndRotateAsync(
        string refreshToken, string? createdByIp, CancellationToken ct);

    Task RevokeAsync(string refreshToken, string? reason, CancellationToken ct);

    Task RevokeAllForUserAsync(string userId, string? reason, CancellationToken ct);
}
