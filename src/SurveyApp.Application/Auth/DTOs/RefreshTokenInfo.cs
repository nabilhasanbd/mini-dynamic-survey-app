namespace SurveyApp.Application.Auth.DTOs;

public sealed class RefreshTokenInfo
{
    public string Token { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }
}

public sealed class RefreshTokenValidationResult
{
    public bool Success { get; set; }

    public string? UserId { get; set; }

    public string? ErrorMessage { get; set; }

    public RefreshTokenInfo? NewToken { get; set; }
}
