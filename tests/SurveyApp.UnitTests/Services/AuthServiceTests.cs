using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SurveyApp.Application.Auth.DTOs;
using SurveyApp.Application.Auth.Interfaces;
using SurveyApp.Application.Auth.Services;
using SurveyApp.Application.Auth.Validators;
using SurveyApp.Application.Common.Exceptions;
using SurveyApp.Application.Common.Interfaces;
using SurveyApp.Domain.Constants;
using SurveyApp.Domain.Entities;

namespace SurveyApp.UnitTests.Services;

public class AuthServiceTests
{
    private readonly Mock<IIdentityService> _identity = new();
    private readonly Mock<IJwtTokenService> _jwt = new();
    private readonly Mock<IRefreshTokenService> _refresh = new();
    private readonly Mock<ICurrentUserService> _current = new();

    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _current.SetupGet(c => c.IpAddress).Returns("127.0.0.1");

        _jwt.Setup(j => j.GenerateAccessTokenAsync(It.IsAny<ApplicationUser>(), It.IsAny<IList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(("access-token", DateTime.UtcNow.AddHours(1)));

        _refresh.Setup(r => r.IssueAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RefreshTokenInfo { Token = "refresh-token", ExpiresAtUtc = DateTime.UtcNow.AddDays(7) });

        _service = new AuthService(
            _identity.Object,
            _jwt.Object,
            _refresh.Object,
            _current.Object,
            NullLogger<AuthService>.Instance,
            new RegisterRequestValidator(),
            new LoginRequestValidator(),
            new RefreshTokenRequestValidator(),
            new LogoutRequestValidator());
    }

    private static ApplicationUser User(bool active = true) => new()
    {
        Id = "user-1",
        Email = "user@example.com",
        UserName = "user@example.com",
        FullName = "Test User",
        IsActive = active,
        CreatedAt = DateTime.UtcNow
    };

    private static RegisterRequest ValidRegister() => new()
    {
        FullName = "Test User",
        Email = "user@example.com",
        Password = "Str0ng!Pass",
        ConfirmPassword = "Str0ng!Pass"
    };

    [Fact]
    public async Task RegisterAsync_Should_Return_AuthResponse_When_Valid()
    {
        _identity.Setup(i => i.FindByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ApplicationUser?)null);
        _identity.Setup(i => i.CreateUserAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(User());
        _identity.Setup(i => i.GetRolesAsync(It.IsAny<ApplicationUser>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { Roles.SurveyCreator });

        var response = await _service.RegisterAsync(ValidRegister(), CancellationToken.None);

        response.AccessToken.Should().Be("access-token");
        response.RefreshToken.Should().Be("refresh-token");
        response.User.Email.Should().Be("user@example.com");
        response.User.Role.Should().Be(Roles.SurveyCreator);

        _identity.Verify(i => i.AssignRoleAsync(It.IsAny<ApplicationUser>(), Roles.SurveyCreator, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_Should_Throw_Conflict_When_Email_Exists()
    {
        _identity.Setup(i => i.FindByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(User());

        var act = () => _service.RegisterAsync(ValidRegister(), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task RegisterAsync_Should_Throw_ValidationException_When_Request_Invalid()
    {
        var request = ValidRegister();
        request.Email = "bad";

        var act = () => _service.RegisterAsync(request, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task LoginAsync_Should_Return_AuthResponse_When_Credentials_Valid()
    {
        _identity.Setup(i => i.FindByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(User());
        _identity.Setup(i => i.CheckPasswordAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _identity.Setup(i => i.GetRolesAsync(It.IsAny<ApplicationUser>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { Roles.SurveyCreator });

        var response = await _service.LoginAsync(new LoginRequest
        {
            Email = "user@example.com",
            Password = "Str0ng!Pass"
        }, CancellationToken.None);

        response.AccessToken.Should().Be("access-token");
        response.RefreshToken.Should().Be("refresh-token");
    }

    [Fact]
    public async Task LoginAsync_Should_Throw_Unauthorized_When_User_NotFound()
    {
        _identity.Setup(i => i.FindByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ApplicationUser?)null);

        var act = () => _service.LoginAsync(new LoginRequest { Email = "x@example.com", Password = "p" }, CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>();
    }

    [Fact]
    public async Task LoginAsync_Should_Throw_Unauthorized_When_Password_Invalid()
    {
        _identity.Setup(i => i.FindByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(User());
        _identity.Setup(i => i.CheckPasswordAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var act = () => _service.LoginAsync(new LoginRequest { Email = "user@example.com", Password = "wrong" }, CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>();
    }

    [Fact]
    public async Task LoginAsync_Should_Throw_Unauthorized_When_Account_Inactive()
    {
        _identity.Setup(i => i.FindByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(User(active: false));

        var act = () => _service.LoginAsync(new LoginRequest { Email = "user@example.com", Password = "x" }, CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>();
    }

    [Fact]
    public async Task RefreshTokenAsync_Should_Return_New_AuthResponse_When_Valid()
    {
        _refresh.Setup(r => r.ValidateAndRotateAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RefreshTokenValidationResult
            {
                Success = true,
                UserId = "user-1",
                NewToken = new RefreshTokenInfo { Token = "rotated", ExpiresAtUtc = DateTime.UtcNow.AddDays(7) }
            });
        _identity.Setup(i => i.FindByIdAsync("user-1", It.IsAny<CancellationToken>())).ReturnsAsync(User());
        _identity.Setup(i => i.GetRolesAsync(It.IsAny<ApplicationUser>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { Roles.SurveyCreator });

        var response = await _service.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = "rotated" }, CancellationToken.None);

        response.RefreshToken.Should().Be("rotated");
        _refresh.Verify(r => r.IssueAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RefreshTokenAsync_Should_Throw_Unauthorized_When_Token_Invalid()
    {
        _refresh.Setup(r => r.ValidateAndRotateAsync(It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RefreshTokenValidationResult { Success = false, ErrorMessage = "bad" });

        var act = () => _service.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = "bad" }, CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedException>();
    }

    [Fact]
    public async Task LogoutAsync_Should_Revoke_Refresh_Token()
    {
        await _service.LogoutAsync(new LogoutRequest { RefreshToken = "refresh-token" }, CancellationToken.None);

        _refresh.Verify(r => r.RevokeAsync("refresh-token", It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
