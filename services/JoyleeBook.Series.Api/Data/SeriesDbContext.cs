using Microsoft.EntityFrameworkCore;
namespace JoyleeBook.Series.Api.Data;
public sealed class SeriesDbContext(DbContextOptions<SeriesDbContext> options) : DbContext(options) { }

