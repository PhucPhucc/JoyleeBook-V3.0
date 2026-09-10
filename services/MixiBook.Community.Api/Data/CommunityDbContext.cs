using Microsoft.EntityFrameworkCore;
namespace MixiBook.Community.Api.Data;
public sealed class CommunityDbContext(DbContextOptions<CommunityDbContext> options) : DbContext(options) { }

