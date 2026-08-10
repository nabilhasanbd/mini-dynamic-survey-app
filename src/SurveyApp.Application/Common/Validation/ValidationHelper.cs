using FluentValidation;
using ValidationException = SurveyApp.Application.Common.Exceptions.ValidationException;

namespace SurveyApp.Application.Common.Validation;

public static class ValidationHelper
{
    public static async Task ValidateAsync<T>(IValidator<T> validator, T instance, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(instance, ct);
        if (result.IsValid)
        {
            return;
        }

        var errors = result.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

        throw new ValidationException(errors);
    }
}
