namespace SurveyApp.Application.Common.Interfaces;

public interface ICurrentUserService
{
    string? UserId { get; }

    string? IpAddress { get; }
}
