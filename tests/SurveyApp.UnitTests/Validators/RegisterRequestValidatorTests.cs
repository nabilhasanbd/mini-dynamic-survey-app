using FluentAssertions;
using FluentValidation.TestHelper;
using SurveyApp.Application.Auth.DTOs;
using SurveyApp.Application.Auth.Validators;

namespace SurveyApp.UnitTests.Validators;

public class RegisterRequestValidatorTests
{
    private readonly RegisterRequestValidator _validator = new();

    private static RegisterRequest Valid() => new()
    {
        FullName = "Jane Doe",
        Email = "jane@example.com",
        Password = "Str0ng!Pass",
        ConfirmPassword = "Str0ng!Pass"
    };

    [Fact]
    public void Should_Pass_When_Request_Is_Valid()
    {
        var result = _validator.TestValidate(Valid());
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Should_Fail_When_Email_Is_Invalid(string email)
    {
        var request = Valid();
        request.Email = email;

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void Should_Fail_When_Password_Is_Weak()
    {
        var request = Valid();
        request.Password = "weak";
        request.ConfirmPassword = "weak";

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void Should_Fail_When_Passwords_Do_Not_Match()
    {
        var request = Valid();
        request.ConfirmPassword = "Different!1";

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.ConfirmPassword);
    }

    [Fact]
    public void Should_Fail_When_FullName_Is_Empty()
    {
        var request = Valid();
        request.FullName = "";

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.FullName);
    }
}
