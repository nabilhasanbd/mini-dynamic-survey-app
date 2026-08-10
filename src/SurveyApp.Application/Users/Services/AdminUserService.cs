using FluentValidation;
using Microsoft.Extensions.Logging;
using SurveyApp.Application.Auth.Interfaces;
using SurveyApp.Application.Common.Exceptions;
using SurveyApp.Application.Common.Validation;
using SurveyApp.Application.Users.DTOs;
using SurveyApp.Application.Users.Interfaces;
using SurveyApp.Application.Users.Validators;
using SurveyApp.Domain.Constants;
using SurveyApp.Domain.Entities;

namespace SurveyApp.Application.Users.Services;

public sealed class AdminUserService : IAdminUserService
{
    private readonly IIdentityService _identity;
    private readonly IRefreshTokenService _refresh;
    private readonly ILogger<AdminUserService> _logger;
    private readonly IValidator<AdminCreateUserRequest> _createValidator;
    private readonly IValidator<UpdateUserRoleRequest> _roleValidator;
    private readonly IValidator<ResetUserPasswordRequest> _resetValidator;

    public AdminUserService(
        IIdentityService identity,
        IRefreshTokenService refresh,
        ILogger<AdminUserService> logger,
        IValidator<AdminCreateUserRequest> createValidator,
        IValidator<UpdateUserRoleRequest> roleValidator,
        IValidator<ResetUserPasswordRequest> resetValidator)
    {
        _identity = identity;
        _refresh = refresh;
        _logger = logger;
        _createValidator = createValidator;
        _roleValidator = roleValidator;
        _resetValidator = resetValidator;
    }

    public async Task<UserDetailDto> CreateUserAsync(AdminCreateUserRequest request, CancellationToken ct)
    {
        await ValidationHelper.ValidateAsync(_createValidator, request, ct);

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
        await _identity.AssignRoleAsync(created, request.Role, ct);

        _logger.LogInformation("Admin created user {UserId} with role {Role}.", created.Id, request.Role);
        return Map(created, new[] { request.Role });
    }

    public async Task<IReadOnlyList<UserDetailDto>> GetUsersAsync(CancellationToken ct)
    {
        var users = await _identity.GetUsersAsync(ct);
        var result = new List<UserDetailDto>(users.Count);
        foreach (var user in users)
        {
            var roles = await _identity.GetRolesAsync(user, ct);
            result.Add(Map(user, roles));
        }

        return result;
    }

    public async Task<UserDetailDto> GetUserByIdAsync(string userId, CancellationToken ct)
    {
        var user = await GetRequiredUserAsync(userId, ct);
        var roles = await _identity.GetRolesAsync(user, ct);
        return Map(user, roles);
    }

    public async Task<UserDetailDto> SetActiveStatusAsync(string userId, bool isActive, CancellationToken ct)
    {
        var user = await GetRequiredUserAsync(userId, ct);

        user.IsActive = isActive;
        user.UpdatedAt = DateTime.UtcNow;
        await _identity.UpdateUserAsync(user, ct);

        if (!isActive)
        {
            await _refresh.RevokeAllForUserAsync(userId, "Account deactivated.", ct);
        }

        var roles = await _identity.GetRolesAsync(user, ct);
        _logger.LogInformation("Admin set user {UserId} active status to {IsActive}.", userId, isActive);
        return Map(user, roles);
    }

    public async Task<UserDetailDto> UpdateRoleAsync(string userId, UpdateUserRoleRequest request, CancellationToken ct)
    {
        await ValidationHelper.ValidateAsync(_roleValidator, request, ct);

        var user = await GetRequiredUserAsync(userId, ct);
        await _identity.ReplaceRolesAsync(user, request.Role, ct);

        user.UpdatedAt = DateTime.UtcNow;
        await _identity.UpdateUserAsync(user, ct);

        var roles = await _identity.GetRolesAsync(user, ct);
        _logger.LogInformation("Admin changed user {UserId} role to {Role}.", userId, request.Role);
        return Map(user, roles);
    }

    public async Task ResetPasswordAsync(string userId, ResetUserPasswordRequest request, CancellationToken ct)
    {
        await ValidationHelper.ValidateAsync(_resetValidator, request, ct);

        var user = await GetRequiredUserAsync(userId, ct);
        await _identity.ResetPasswordAsync(user, request.NewPassword, ct);
        await _refresh.RevokeAllForUserAsync(userId, "Password reset by administrator.", ct);

        _logger.LogInformation("Admin reset password for user {UserId}.", userId);
    }

    private async Task<ApplicationUser> GetRequiredUserAsync(string userId, CancellationToken ct)
    {
        return await _identity.FindByIdAsync(userId, ct)
            ?? throw new NotFoundException("User not found.");
    }

    private static UserDetailDto Map(ApplicationUser user, IList<string> roles)
    {
        return new UserDetailDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            Role = roles.FirstOrDefault() ?? string.Empty,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
    }
}
