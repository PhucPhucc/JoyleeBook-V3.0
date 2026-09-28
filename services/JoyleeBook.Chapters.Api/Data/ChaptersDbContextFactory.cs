using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Chapters.Api.Data;

public sealed class ChaptersDbContextFactory : IDesignTimeDbContextFactory<ChaptersDbContext>
{
    public ChaptersDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Database")
            ?? "Server=localhost;Database=ChaptersDbContext;Trusted_Connection=True;MultipleActiveResultSets=true";

        var options = new DbContextOptionsBuilder<ChaptersDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new ChaptersDbContext(options);
    }
}
