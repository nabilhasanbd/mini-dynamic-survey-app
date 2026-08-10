using FluentValidation;
using Microsoft.Extensions.Logging;
using SurveyApp.Application.Auth.DTOs;
using SurveyApp.Application.Auth.Interfaces;
using SurveyApp.Application.Common.Exceptions;
using SurveyApp.Application.Common.Validation;
using SurveyApp.Application.Users.DTOs;
using SurveyApp.Application.Users.Interfaces;
using SurveyApp.Application.Users.Validators;
using SurveyApp.Domain.Entities;

namespace SurveyApp.Application.Users.Services;

public sealed class UserService : IUserService
{
    private readonly IIdentityService _identity;
    private readonly IRefreshTokenService _refresh;
    private readonly ILogger<UserService> _logger;
    private readonly IValidator<UpdateProfileRequest> _updateValidator;
    private readonly IValidator<ChangePasswordRequest> _changeValidator;

    public UserService(
        IIdentityService identity,
        IRefreshTokenService refresh,
        ILogger<UserService> logger,
        IValidator<UpdateProfileRequest> updateValidator,
        IValidator<ChangePasswordRequest> changeValidator)
    {
        _identity = identity;
        _refresh = refresh;
        _logger = logger;
        _updateValidator = updateValidator;
        _changeValidator = changeValidator;
    }

    public async Task<UserDto> GetCurrentUserAsync(string userId, CancellationToken ct)
    {
        var user = await GetRequiredUserAsync(userId, ct);
        var roles = await _identity.GetRolesAsync(user, ct);
        return Map(user, roles);
    }

    public async Task<UserDto> UpdateProfileAsync(string userId, UpdateProfileRequest request, CancellationToken ct)
    {
        await ValidationHelper.ValidateAsync(_updateValidator, request, ct);

        var user = await GetRequiredUserAsync(userId, ct);
        user.FullName = request.FullName;
        user.UpdatedAt = DateTime.UtcNow;
        await _identity.UpdateUserAsync(user, ct);

        var roles = await _identity.GetRolesAsync(user, ct);
        _logger.LogInformation("User {UserId} updated their profile.", userId);

        return Map(user, roles);
    }

    public async Task ChangePasswordAsync(string userId, ChangePasswordRequest request, CancellationToken ct)
    {
        await ValidationHelper.ValidateAsync(_changeValidator, request, ct);

        var user = await GetRequiredUserAsync(userId, ct);
        await _identity.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword, ct);
        await _refresh.RevokeAllForUserAsync(userId, "Password changed.", ct);

        _logger.LogInformation("User {UserId} changed their password.", userId);
    }

    private async Task<ApplicationUser> GetRequiredUserAsync(string userId, CancellationToken ct)
    {
        return await _identity.FindByIdAsync(userId, ct)
            ?? throw new NotFoundException("User not found.");
    }

    private static UserDto Map(ApplicationUser user, IList<string> roles)
    {
        return new UserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            Role = roles.FirstOrDefault() ?? string.Empty,
            CreatedAt = user.CreatedAt
        };
    }
}
