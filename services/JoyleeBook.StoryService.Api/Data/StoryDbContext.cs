using JoyleeBook.StoryService.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.StoryService.Api.Data;

public sealed class StoryDbContext(DbContextOptions<StoryDbContext> options) : DbContext(options)
{
    public DbSet<Story> Stories => Set<Entities.Story>();
}

