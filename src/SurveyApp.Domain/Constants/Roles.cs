namespace SurveyApp.Domain.Constants;

public static class Roles
{
    public const string Admin = "Admin";
    public const string SurveyCreator = "Survey Creator";

    public static readonly string[] All = { Admin, SurveyCreator };
}
