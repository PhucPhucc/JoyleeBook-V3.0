using Microsoft.EntityFrameworkCore;
namespace MixiBook.Chapters.Api.Data;
public sealed class ChaptersDbContext(DbContextOptions<ChaptersDbContext> options) : DbContext(options) { }

