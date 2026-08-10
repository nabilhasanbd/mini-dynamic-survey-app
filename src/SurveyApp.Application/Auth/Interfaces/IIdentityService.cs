using SurveyApp.Domain.Entities;

namespace SurveyApp.Application.Auth.Interfaces;

public interface IIdentityService
{
    Task<ApplicationUser?> FindByEmailAsync(string email, CancellationToken ct);

    Task<ApplicationUser?> FindByIdAsync(string userId, CancellationToken ct);

    Task<ApplicationUser> CreateUserAsync(ApplicationUser user, string password, CancellationToken ct);

    Task<bool> CheckPasswordAsync(ApplicationUser user, string password, CancellationToken ct);

    Task<IList<string>> GetRolesAsync(ApplicationUser user, CancellationToken ct);

    Task AssignRoleAsync(ApplicationUser user, string role, CancellationToken ct);

    Task ReplaceRolesAsync(ApplicationUser user, string newRole, CancellationToken ct);

    Task ChangePasswordAsync(ApplicationUser user, string currentPassword, string newPassword, CancellationToken ct);

    Task ResetPasswordAsync(ApplicationUser user, string newPassword, CancellationToken ct);

    Task UpdateUserAsync(ApplicationUser user, CancellationToken ct);

    Task<bool> RoleExistsAsync(string role, CancellationToken ct);

    Task CreateRoleAsync(string role, CancellationToken ct);

    Task<IReadOnlyList<ApplicationUser>> GetUsersAsync(CancellationToken ct);
}
