using Microsoft.EntityFrameworkCore;
using PaymentService.Domain.Entities;

namespace PaymentService.Infrastructure.Data;

/// <summary>
/// Infrastructure Layer: Database Context
/// Entity Framework Core configuration
/// </summary>
public class PaymentDbContext : DbContext
{
    public PaymentDbContext(DbContextOptions<PaymentDbContext> options) : base(options)
    {
    }

    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Token).IsRequired().HasMaxLength(50);
            entity.HasIndex(e => e.Token).IsUnique();
            entity.Property(e => e.TerminalNo).IsRequired().HasMaxLength(50);
            entity.Property(e => e.ReservationNumber).IsRequired().HasMaxLength(50);
            entity.Property(e => e.PhoneNumber).IsRequired().HasMaxLength(20);
            entity.Property(e => e.RedirectUrl).IsRequired();
            entity.Property(e => e.Amount).HasPrecision(18, 2);
        });
    }
}
