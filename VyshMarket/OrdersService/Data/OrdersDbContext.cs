using Microsoft.EntityFrameworkCore;
using OrdersService.Models;
namespace OrdersService.Data;

public class OrdersDbContext : DbContext {
    public OrdersDbContext(DbContextOptions<OrdersDbContext> options) : base(options) {
    }
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    protected override void OnModelCreating(ModelBuilder modelBuilder) {
        modelBuilder.Entity<Order>(entity => {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.Description).IsRequired().HasMaxLength(500);
            entity.Property(x => x.Status).HasConversion<string>();
            entity.HasIndex(x => x.UserId);
        });
        modelBuilder.Entity<OutboxMessage>(entity => {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Payload).IsRequired();
            entity.HasIndex(x => x.ProcessedAt);
        });
    }
}