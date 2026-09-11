using Microsoft.EntityFrameworkCore;
namespace JoyleeBook.Library.Api.Data;
public sealed class LibraryDbContext(DbContextOptions<LibraryDbContext> options) : DbContext(options) { }

