using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace JoyleeBook.Chapters.Api.Data;

public sealed class ChaptersDbContextFactory : IDesignTimeDbContextFactory<ChaptersDbContext>
{
    public ChaptersDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Database")
            ?? "Server=localhost;Database=ChaptersDb;Trusted_Connection=True;TrustServerCertificate=True";

        var options = new DbContextOptionsBuilder<ChaptersDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new ChaptersDbContext(options);
    }
}
