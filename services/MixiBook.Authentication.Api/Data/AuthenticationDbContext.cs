using Microsoft.EntityFrameworkCore;
namespace MixiBook.Authentication.Api.Data;
public sealed class AuthenticationDbContext(DbContextOptions<AuthenticationDbContext> options) : DbContext(options) { }

