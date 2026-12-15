using LayeredCraft.OptimizedEnums;
using LayeredCraft.OptimizedEnums.EFCore;
using Microsoft.EntityFrameworkCore;

namespace LayeredCraft.OptimizedEnums.EFCore.DynamoDb.Tests;

// Real generated converters: the EFCore generator runs as an analyzer on this project.
[OptimizedEnumEfCore(OptimizedEnumEfCoreStorage.ByValue)]
public sealed partial class OrderStatus : OptimizedEnum<OrderStatus, int>
{
    public static readonly OrderStatus Pending = new(1, nameof(Pending));
    public static readonly OrderStatus Paid = new(2, nameof(Paid));
    public static readonly OrderStatus Shipped = new(3, nameof(Shipped));
    private OrderStatus(int value, string name) : base(value, name) { }
}

[OptimizedEnumEfCore(OptimizedEnumEfCoreStorage.ByName)]
public sealed partial class Currency : OptimizedEnum<Currency, string>
{
    public static readonly Currency Usd = new("USD", nameof(Usd));
    public static readonly Currency Eur = new("EUR", nameof(Eur));
    private Currency(string value, string name) : base(value, name) { }
}

public sealed class Address
{
    public string City { get; set; } = "";
    public Currency Currency { get; set; } = Currency.Usd;
}

public sealed class Line
{
    public string Sku { get; set; } = "";
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
}

public sealed class Order
{
    public string Pk { get; set; } = "";
    public string Group { get; set; } = "";
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public OrderStatus? OptionalStatus { get; set; }
    public Currency Currency { get; set; } = Currency.Usd;
    public Address Ship { get; set; } = new();
    public List<Line> Lines { get; set; } = [];
}

public sealed class OrdersDb(DbContextOptions<OrdersDb> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder) => builder.ConfigureOptimizedEnums();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.Entity<Order>(b =>
        {
            b.ToDynamoTable("Orders");
            b.HasPartitionKey(x => x.Pk);
            b.ComplexProperty(x => x.Ship);
            b.ComplexCollection(x => x.Lines);
        });
}
