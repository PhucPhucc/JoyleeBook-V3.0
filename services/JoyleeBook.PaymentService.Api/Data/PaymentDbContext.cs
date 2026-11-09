using Microsoft.EntityFrameworkCore;
using JoyleeBook.PaymentService.Api.Entities;

namespace JoyleeBook.PaymentService.Api.Data;

public sealed class PaymentDbContext : DbContext
{
    public PaymentDbContext(DbContextOptions<PaymentDbContext> options) : base(options)
    {
    }
    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<DonationTransaction> DonationTransactions => Set<DonationTransaction>();
    public DbSet<WalletTransactionHistory> WalletTransactionHistories => Set<WalletTransactionHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Wallet>(entity =>
        {
            entity.ToTable("Wallets", t =>
            {
                t.HasCheckConstraint("CK_Wallets_Balance_NonNegative", "[Balance] >= 0");
            });

            entity.HasKey(w => w.Id);
            entity.HasIndex(w => w.UserId).IsUnique();

            entity.Property(w => w.Balance)
                .IsRequired()
                .HasDefaultValue(0L);

            entity.Property(w => w.RowVersion)
                .IsRowVersion();
        });

        modelBuilder.Entity<PaymentTransaction>(entity =>
        {
            entity.ToTable("PaymentTransactions");

            entity.HasKey(t => t.Id);
            entity.HasIndex(t => t.OrderCode).IsUnique();
            entity.HasIndex(t => t.UserId);
            entity.HasIndex(t => t.Status);

            entity.Property(t => t.Status)
                .IsRequired()
                .HasMaxLength(32);

            entity.Property(t => t.PaymentGateway)
                .IsRequired()
                .HasMaxLength(64);

            entity.Property(t => t.PaymentUrl)
                .HasMaxLength(2048);

            entity.Property(t => t.QrCode)
                .HasMaxLength(2048);

            entity.Property(t => t.ExternalTransactionId)
                .HasMaxLength(128);

            entity.Property(t => t.FailureReason)
                .HasMaxLength(512);
        });

        modelBuilder.Entity<DonationTransaction>(entity =>
        {
            entity.ToTable("DonationTransactions");

            entity.HasKey(d => d.Id);
            entity.HasIndex(d => d.StoryId);
            entity.HasIndex(d => d.AuthorId);
            entity.HasIndex(d => d.SenderUserId);

            entity.Property(d => d.Message)
                .HasMaxLength(500);
        });

        modelBuilder.Entity<WalletTransactionHistory>(entity =>
        {
            entity.ToTable("WalletTransactionHistories");

            entity.HasKey(h => h.Id);
            entity.HasIndex(h => new { h.UserId, h.CreatedAtUtc });

            entity.Property(h => h.Type)
                .IsRequired()
                .HasMaxLength(32);

            entity.Property(h => h.ReferenceType)
                .HasMaxLength(64);

            entity.Property(h => h.Description)
                .HasMaxLength(256);
        });
    }
}
