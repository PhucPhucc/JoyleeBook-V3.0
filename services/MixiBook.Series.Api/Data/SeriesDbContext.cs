using Microsoft.EntityFrameworkCore;
namespace MixiBook.Series.Api.Data;
public sealed class SeriesDbContext(DbContextOptions<SeriesDbContext> options) : DbContext(options) { }

