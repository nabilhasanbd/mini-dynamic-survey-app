using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using SurveyApp.Application.Common.Interfaces;

namespace SurveyApp.Infrastructure.Services;

public sealed class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUserService(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public string? UserId =>
        _accessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    public string? IpAddress =>
        _accessor.HttpContext?.Connection?.RemoteIpAddress?.ToString();
}
