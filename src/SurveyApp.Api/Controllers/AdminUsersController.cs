using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SurveyApp.Application.Users.DTOs;
using SurveyApp.Application.Users.Interfaces;
using SurveyApp.Domain.Constants;

namespace SurveyApp.Api.Controllers;

[ApiController]
[Authorize(Roles = Roles.Admin)]
[Route("api/admin/users")]
public class AdminUsersController : ControllerBase
{
    private readonly IAdminUserService _adminUserService;

    public AdminUsersController(IAdminUserService adminUserService)
    {
        _adminUserService = adminUserService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<UserDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers(CancellationToken ct)
    {
        var users = await _adminUserService.GetUsersAsync(ct);
        return Ok(users);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(UserDetailDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUserById([FromRoute] string id, CancellationToken ct)
    {
        var user = await _adminUserService.GetUserByIdAsync(id, ct);
        return Ok(user);
    }

    [HttpPost]
    [ProducesResponseType(typeof(UserDetailDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateUser([FromBody] AdminCreateUserRequest request, CancellationToken ct)
    {
        var user = await _adminUserService.CreateUserAsync(request, ct);
        return CreatedAtAction(nameof(GetUserById), new { id = user.Id }, user);
    }

    [HttpPost("{id}/activate")]
    [ProducesResponseType(typeof(UserDetailDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Activate([FromRoute] string id, CancellationToken ct)
    {
        var user = await _adminUserService.SetActiveStatusAsync(id, isActive: true, ct);
        return Ok(user);
    }

    [HttpPost("{id}/deactivate")]
    [ProducesResponseType(typeof(UserDetailDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Deactivate([FromRoute] string id, CancellationToken ct)
    {
        var user = await _adminUserService.SetActiveStatusAsync(id, isActive: false, ct);
        return Ok(user);
    }

    [HttpPut("{id}/role")]
    [ProducesResponseType(typeof(UserDetailDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateRole([FromRoute] string id, [FromBody] UpdateUserRoleRequest request, CancellationToken ct)
    {
        var user = await _adminUserService.UpdateRoleAsync(id, request, ct);
        return Ok(user);
    }

    [HttpPost("{id}/reset-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResetPassword([FromRoute] string id, [FromBody] ResetUserPasswordRequest request, CancellationToken ct)
    {
        await _adminUserService.ResetPasswordAsync(id, request, ct);
        return NoContent();
    }
}
