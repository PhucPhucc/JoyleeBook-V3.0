using Microsoft.EntityFrameworkCore;
namespace MixiBook.Notification.Api.Data;
public sealed class NotificationDbContext(DbContextOptions<NotificationDbContext> options) : DbContext(options) { }

