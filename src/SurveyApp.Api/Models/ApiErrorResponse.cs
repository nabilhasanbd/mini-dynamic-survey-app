namespace SurveyApp.Api.Models;

public sealed class ApiErrorResponse
{
    public bool Success { get; init; } = false;

    public string Message { get; init; } = string.Empty;

    public string[] Errors { get; init; } = Array.Empty<string>();

    public string? TraceId { get; init; }
}
