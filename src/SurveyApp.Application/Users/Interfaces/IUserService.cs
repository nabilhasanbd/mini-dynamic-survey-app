using SurveyApp.Application.Auth.DTOs;
using SurveyApp.Application.Users.DTOs;

namespace SurveyApp.Application.Users.Interfaces;

public interface IUserService
{
    Task<UserDto> GetCurrentUserAsync(string userId, CancellationToken ct);

    Task<UserDto> UpdateProfileAsync(string userId, UpdateProfileRequest request, CancellationToken ct);

    Task ChangePasswordAsync(string userId, ChangePasswordRequest request, CancellationToken ct);
}

public interface IAdminUserService
{
    Task<UserDetailDto> CreateUserAsync(AdminCreateUserRequest request, CancellationToken ct);

    Task<IReadOnlyList<UserDetailDto>> GetUsersAsync(CancellationToken ct);

    Task<UserDetailDto> GetUserByIdAsync(string userId, CancellationToken ct);

    Task<UserDetailDto> SetActiveStatusAsync(string userId, bool isActive, CancellationToken ct);

    Task<UserDetailDto> UpdateRoleAsync(string userId, UpdateUserRoleRequest request, CancellationToken ct);

    Task ResetPasswordAsync(string userId, ResetUserPasswordRequest request, CancellationToken ct);
}
