using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using SurveyApp.Api.Models;
using SurveyApp.Application.Auth.DTOs;
using Xunit;

namespace SurveyApp.IntegrationTests;

public class AuthFlowIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public AuthFlowIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private static RegisterRequest ValidRegister(string email) => new()
    {
        FullName = "Integration User",
        Email = email,
        Password = "Str0ng!Pass",
        ConfirmPassword = "Str0ng!Pass"
    };

    [Fact]
    public async Task Register_Should_Return_200_And_Tokens()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", ValidRegister($"user{Guid.NewGuid():N}@test.com"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        auth.Should().NotBeNull();
        auth!.AccessToken.Should().NotBeNullOrWhiteSpace();
        auth.RefreshToken.Should().NotBeNullOrWhiteSpace();
        auth.ExpiresIn.Should().BeGreaterThan(0);
        auth.User.Email.Should().Contain("@test.com");
    }

    [Fact]
    public async Task Login_Should_Return_200_After_Registration()
    {
        var email = $"login{Guid.NewGuid():N}@test.com";
        await _client.PostAsJsonAsync("/api/auth/register", ValidRegister(email));

        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = email,
            Password = "Str0ng!Pass"
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        auth!.AccessToken.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Login_With_Wrong_Password_Should_Return_401()
    {
        var email = $"bad{Guid.NewGuid():N}@test.com";
        await _client.PostAsJsonAsync("/api/auth/register", ValidRegister(email));

        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = email,
            Password = "WrongPassword!1"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        error!.Success.Should().BeFalse();
    }

    [Fact]
    public async Task Me_With_Valid_Token_Should_Return_Profile()
    {
        var email = $"me{Guid.NewGuid():N}@test.com";
        var register = await _client.PostAsJsonAsync("/api/auth/register", ValidRegister(email));
        var auth = await register.Content.ReadFromJsonAsync<AuthResponse>();

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/users/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        user!.Email.Should().Be(email);
    }

    [Fact]
    public async Task Me_Without_Token_Should_Return_401()
    {
        var response = await _client.GetAsync("/api/users/me");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RefreshToken_Should_Return_New_Tokens()
    {
        var email = $"refresh{Guid.NewGuid():N}@test.com";
        var register = await _client.PostAsJsonAsync("/api/auth/register", ValidRegister(email));
        var auth = await register.Content.ReadFromJsonAsync<AuthResponse>();

        var response = await _client.PostAsJsonAsync("/api/auth/refresh-token", new RefreshTokenRequest
        {
            RefreshToken = auth!.RefreshToken
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var refreshed = await response.Content.ReadFromJsonAsync<AuthResponse>();
        refreshed!.AccessToken.Should().NotBeNullOrWhiteSpace();
        refreshed.RefreshToken.Should().NotBe(auth.RefreshToken);
    }

    [Fact]
    public async Task Register_With_Invalid_Email_Should_Return_400()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", ValidRegister("not-an-email"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
