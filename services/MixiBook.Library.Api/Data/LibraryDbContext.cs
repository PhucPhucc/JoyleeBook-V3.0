using Microsoft.EntityFrameworkCore;
namespace MixiBook.Library.Api.Data;
public sealed class LibraryDbContext(DbContextOptions<LibraryDbContext> options) : DbContext(options) { }

