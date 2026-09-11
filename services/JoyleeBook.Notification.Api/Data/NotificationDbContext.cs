using Microsoft.EntityFrameworkCore;
namespace JoyleeBook.Notification.Api.Data;
public sealed class NotificationDbContext(DbContextOptions<NotificationDbContext> options) : DbContext(options) { }

