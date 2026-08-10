using FluentAssertions;
using FluentValidation.TestHelper;
using SurveyApp.Application.Users.DTOs;
using SurveyApp.Application.Users.Validators;

namespace SurveyApp.UnitTests.Validators;

public class ChangePasswordRequestValidatorTests
{
    private readonly ChangePasswordRequestValidator _validator = new();

    private static ChangePasswordRequest Valid() => new()
    {
        CurrentPassword = "Old!Pass1",
        NewPassword = "New!Pass2",
        ConfirmNewPassword = "New!Pass2"
    };

    [Fact]
    public void Should_Pass_When_Request_Is_Valid()
    {
        var result = _validator.TestValidate(Valid());
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Should_Fail_When_New_Password_Equals_Current_Password()
    {
        var request = Valid();
        request.NewPassword = "Old!Pass1";
        request.ConfirmNewPassword = "Old!Pass1";

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.NewPassword);
    }

    [Fact]
    public void Should_Fail_When_Passwords_Do_Not_Match()
    {
        var request = Valid();
        request.ConfirmNewPassword = "Mismatch!1";

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.ConfirmNewPassword);
    }
}
