using Microsoft.EntityFrameworkCore;
namespace JoyleeBook.Community.Api.Data;
public sealed class CommunityDbContext(DbContextOptions<CommunityDbContext> options) : DbContext(options) { }

