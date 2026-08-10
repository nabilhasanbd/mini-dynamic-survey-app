namespace SurveyApp.Application.Auth.DTOs;

public sealed class LogoutRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}
