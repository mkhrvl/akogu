using Microsoft.EntityFrameworkCore;

namespace Sample.Web.Infrastructure;

internal sealed class OrderContext : DbContext
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder.UseSqlServer("Server=localhost;Database=Fixture");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var order = modelBuilder.Entity<Order>();
        order.Property(item => item.Amount).HasPrecision(10, 2);
        order.Property(item => item.Status).HasConversion<string>();
    }
}

internal sealed class Order
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public OrderStatus Status { get; set; }
}

internal enum OrderStatus
{
    Pending,
    Paid,
}
