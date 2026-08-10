using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SurveyApp.Application.Auth.Interfaces;
using SurveyApp.Application.Auth.Services;
using SurveyApp.Application.Users.Interfaces;
using SurveyApp.Application.Users.Services;

namespace SurveyApp.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddValidatorsFromAssembly(assembly);

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IAdminUserService, AdminUserService>();

        return services;
    }
}
