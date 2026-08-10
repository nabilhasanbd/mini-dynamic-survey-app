using FluentAssertions;
using FluentValidation.TestHelper;
using SurveyApp.Application.Auth.DTOs;
using SurveyApp.Application.Auth.Validators;

namespace SurveyApp.UnitTests.Validators;

public class LoginRequestValidatorTests
{
    private readonly LoginRequestValidator _validator = new();

    [Fact]
    public void Should_Pass_When_Request_Is_Valid()
    {
        var result = _validator.TestValidate(new LoginRequest
        {
            Email = "user@example.com",
            Password = "AnyPassword!"
        });

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("bad-email")]
    public void Should_Fail_When_Email_Is_Invalid(string email)
    {
        var result = _validator.TestValidate(new LoginRequest { Email = email, Password = "x" });
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void Should_Fail_When_Password_Is_Empty()
    {
        var result = _validator.TestValidate(new LoginRequest { Email = "user@example.com", Password = "" });
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }
}
