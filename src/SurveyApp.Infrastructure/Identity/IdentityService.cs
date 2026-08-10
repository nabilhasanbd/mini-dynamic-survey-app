using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SurveyApp.Application.Common.Exceptions;
using SurveyApp.Application.Auth.Interfaces;
using SurveyApp.Domain.Entities;

namespace SurveyApp.Infrastructure.Identity;

public sealed class IdentityService : IIdentityService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public IdentityService(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public Task<ApplicationUser?> FindByEmailAsync(string email, CancellationToken ct)
        => _userManager.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == email.ToUpperInvariant(), ct);

    public Task<ApplicationUser?> FindByIdAsync(string userId, CancellationToken ct)
        => _userManager.FindByIdAsync(userId);

    public async Task<ApplicationUser> CreateUserAsync(ApplicationUser user, string password, CancellationToken ct)
    {
        var result = await _userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            ThrowForIdentityResult(result);
        }

        return user;
    }

    public Task<bool> CheckPasswordAsync(ApplicationUser user, string password, CancellationToken ct)
        => _userManager.CheckPasswordAsync(user, password);

    public Task<IList<string>> GetRolesAsync(ApplicationUser user, CancellationToken ct)
        => _userManager.GetRolesAsync(user);

    public async Task AssignRoleAsync(ApplicationUser user, string role, CancellationToken ct)
    {
        await EnsureRoleExistsAsync(role, ct);
        await _userManager.AddToRoleAsync(user, role);
    }

    public async Task ReplaceRolesAsync(ApplicationUser user, string newRole, CancellationToken ct)
    {
        await EnsureRoleExistsAsync(newRole, ct);

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (currentRoles.Count > 0)
        {
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
        }

        await _userManager.AddToRoleAsync(user, newRole);
    }

    public async Task ChangePasswordAsync(ApplicationUser user, string currentPassword, string newPassword, CancellationToken ct)
    {
        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded)
        {
            var description = string.Join(" ", result.Errors.Select(e => e.Description));
            throw new BadRequestException(string.IsNullOrWhiteSpace(description)
                ? "Current password is incorrect."
                : description);
        }
    }

    public async Task ResetPasswordAsync(ApplicationUser user, string newPassword, CancellationToken ct)
    {
        var removeResult = await _userManager.RemovePasswordAsync(user);
        if (!removeResult.Succeeded)
        {
            ThrowForIdentityResult(removeResult);
        }

        var addResult = await _userManager.AddPasswordAsync(user, newPassword);
        if (!addResult.Succeeded)
        {
            ThrowForIdentityResult(addResult);
        }
    }

    public async Task UpdateUserAsync(ApplicationUser user, CancellationToken ct)
    {
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            ThrowForIdentityResult(result);
        }
    }

    public Task<bool> RoleExistsAsync(string role, CancellationToken ct)
        => _roleManager.RoleExistsAsync(role);

    public async Task CreateRoleAsync(string role, CancellationToken ct)
    {
        if (!await _roleManager.RoleExistsAsync(role))
        {
            await _roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    public async Task<IReadOnlyList<ApplicationUser>> GetUsersAsync(CancellationToken ct)
    {
        return await _userManager.Users
            .OrderBy(u => u.CreatedAt)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    private async Task EnsureRoleExistsAsync(string role, CancellationToken ct)
    {
        if (!await _roleManager.RoleExistsAsync(role))
        {
            await _roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    private static void ThrowForIdentityResult(IdentityResult result)
    {
        var duplicate = result.Errors.Any(e => e.Code.EndsWith("DuplicateEmail", StringComparison.OrdinalIgnoreCase)
                                               || e.Code.EndsWith("DuplicateUserName", StringComparison.OrdinalIgnoreCase));
        var message = string.Join(" ", result.Errors.Select(e => e.Description));

        if (duplicate)
        {
            throw new ConflictException("Email is already registered.");
        }

        throw new BadRequestException(string.IsNullOrWhiteSpace(message)
            ? "The request could not be processed."
            : message);
    }
}
