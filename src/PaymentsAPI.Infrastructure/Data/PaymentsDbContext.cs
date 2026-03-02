using Microsoft.EntityFrameworkCore;
using PaymentsAPI.Core.Entities;
using PaymentsAPI.Core.Enums;

namespace PaymentsAPI.Infrastructure.Data;

public class PaymentsDbContext : DbContext
{
    public PaymentsDbContext(DbContextOptions<PaymentsDbContext> options) : base(options) { }

    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<User> Users => Set<User>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("Payments");

            entity.HasKey(p => p.Id);

            entity.Property(p => p.Id).HasColumnType("uniqueidentifier").ValueGeneratedOnAdd();

            // ── Properties FIRST (so EF knows column types before indexing) ──
            entity.Property(p => p.ReferenceId).IsRequired().HasMaxLength(128);

            entity.Property(p => p.Currency).IsRequired().HasMaxLength(3);

            entity.Property(p => p.Amount).HasPrecision(18, 4);

            entity.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);

            entity.Property(p => p.FailureReason).HasMaxLength(512);

            entity.Property(p => p.ProcessorTransactionId).HasMaxLength(256);

            entity.Property(p => p.CreatedByUserId).IsRequired().HasMaxLength(128);

            // ── Indexes AFTER properties are fully configured ──
            entity.HasIndex(p => p.ReferenceId).IsUnique() .HasDatabaseName("UQ_Payments_ReferenceId");

            //entity.HasIndex(p => p.Status)
            //      .HasDatabaseName("IX_Payments_Status");

            entity.HasIndex(p => p.CreatedByUserId).HasDatabaseName("IX_Payments_CreatedByUserId");


            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("Users");
                entity.HasKey(u => u.Id);
                entity.Property(u => u.Id)
                      .HasColumnType("uniqueidentifier")
                      .ValueGeneratedOnAdd();

                entity.Property(u => u.Username).IsRequired().HasMaxLength(50);
                entity.Property(u => u.Email).IsRequired().HasMaxLength(256);
                entity.Property(u => u.PasswordHash).IsRequired().HasMaxLength(60);

                entity.HasIndex(u => u.Username).IsUnique().HasDatabaseName("UQ_Users_Username");
                entity.HasIndex(u => u.Email).IsUnique().HasDatabaseName("UQ_Users_Email");
            });
        });
    }
}
