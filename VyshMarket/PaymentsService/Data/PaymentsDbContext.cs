using Microsoft.EntityFrameworkCore;
using PaymentsService.Models;
namespace PaymentsService.Data;

public class PaymentsDbContext : DbContext {
    public PaymentsDbContext(DbContextOptions<PaymentsDbContext> options) : base(options) {
    }
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) {
        modelBuilder.Entity<Account>(entity => {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.UserId).IsUnique();
            entity.Property(x => x.Balance).HasPrecision(18, 2);
            entity.ToTable("Accounts", table => {table.HasCheckConstraint("CK_Accounts_Balance","\"Balance\" >= 0");});
        });

        modelBuilder.Entity<InboxMessage>(entity => {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.OrderId).IsUnique();
            entity.Property(x => x.Payload).IsRequired();
            entity.HasIndex(x => x.ProcessedAt);
        });
        modelBuilder.Entity<OutboxMessage>(entity => {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Payload).IsRequired();
            entity.HasIndex(x => x.ProcessedAt);
        });
    }
}