using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SurveyApp.Infrastructure.Identity;

namespace SurveyApp.Api.DesignTime;

public sealed class SurveyAppDesignTimeFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=surveyapp_design;Username=postgres;Password=postgres")
            .Options;

        return new ApplicationDbContext(options);
    }
}
