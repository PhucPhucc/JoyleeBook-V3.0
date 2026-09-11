using Microsoft.EntityFrameworkCore;
namespace JoyleeBook.Authentication.Api.Data;
public sealed class AuthenticationDbContext(DbContextOptions<AuthenticationDbContext> options) : DbContext(options) { }

