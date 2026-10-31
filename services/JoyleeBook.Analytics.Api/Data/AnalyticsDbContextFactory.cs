using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace JoyleeBook.Analytics.Api.Data;

public sealed class AnalyticsDbContextFactory : IDesignTimeDbContextFactory<AnalyticsDbContext>
{
    public AnalyticsDbContext CreateDbContext(string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
        var currentDir = Directory.GetCurrentDirectory();
        var candidateDirs = new[]
        {
            AppContext.BaseDirectory,
            currentDir,
            Path.Combine(currentDir, "services", "JoyleeBook.Analytics.Api")
        };

        var configBuilder = new ConfigurationBuilder();
        foreach (var dir in candidateDirs.Distinct())
        {
            if (Directory.Exists(dir))
            {
                configBuilder
                    .AddJsonFile(Path.Combine(dir, "appsettings.json"), optional: true)
                    .AddJsonFile(Path.Combine(dir, $"appsettings.{environment}.json"), optional: true);

                if (string.Equals(environment, "Development", StringComparison.OrdinalIgnoreCase))
                {
                    configBuilder.AddJsonFile(Path.Combine(dir, "appsettings.Local.json"), optional: true);
                }
            }
        }

        var configuration = configBuilder.AddEnvironmentVariables().Build();
        var connectionString = configuration.GetConnectionString("Database");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            // Design-time only: creating migrations/bundles does not connect to SQL Server.
            connectionString = "Server=127.0.0.1,14333;Database=AnalyticsDb;User Id=joyleebook_analytics;Password=placeholder;Encrypt=True;TrustServerCertificate=True";
        }

        var options = new DbContextOptionsBuilder<AnalyticsDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new AnalyticsDbContext(options);
    }
}
