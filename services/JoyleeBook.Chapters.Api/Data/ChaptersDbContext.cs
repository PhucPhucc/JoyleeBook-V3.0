using Microsoft.EntityFrameworkCore;
namespace JoyleeBook.Chapters.Api.Data;
public sealed class ChaptersDbContext(DbContextOptions<ChaptersDbContext> options) : DbContext(options) { }

