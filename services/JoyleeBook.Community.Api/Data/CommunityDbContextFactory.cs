using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace JoyleeBook.Community.Api.Data;

public sealed class CommunityDbContextFactory : IDesignTimeDbContextFactory<CommunityDbContext>
{
    public CommunityDbContext CreateDbContext(string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";

        var currentDir = Directory.GetCurrentDirectory();
        var candidateDirs = new[]
        {
            AppContext.BaseDirectory,
            currentDir,
            Path.Combine(currentDir, "services", "JoyleeBook.Community.Api")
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

        configBuilder.AddEnvironmentVariables();
        var configuration = configBuilder.Build();

        var connectionString = configuration.GetConnectionString("Database")
            ?? configuration["ConnectionStrings__Database"]
            ?? configuration["ConnectionStrings:Database"];

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = "Server=127.0.0.1,14333;Database=CommunityDb;User Id=joyleebook_community;Password=placeholder;Encrypt=True;TrustServerCertificate=True";
        }

        var options = new DbContextOptionsBuilder<CommunityDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new CommunityDbContext(options);
    }
}
