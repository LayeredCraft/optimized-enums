using LayeredCraft.OptimizedEnums;
using LayeredCraft.OptimizedEnums.EFCore;
using Microsoft.EntityFrameworkCore;

// Packed-package proof for the EF Core flavor after the 2.0 consolidation and attribute relocation:
// [OptimizedEnumEfCore] resolves to the public attribute in the package (no CS0436), the generator runs, and the
// generated converters, convention hook and per-property helpers work.
var options = new DbContextOptionsBuilder<AppDb>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
await using (var db = new AppDb(options))
{
    db.Orders.Add(new Order { Id = 1, Status = Status.Paid, Currency = Currency.Eur, Shipped = Status.Shipped });
    db.Orders.Add(new Order { Id = 2, Status = Status.Pending, Currency = Currency.Usd });
    await db.SaveChangesAsync();
}

await using (var db = new AppDb(options))
{
    var one = await db.Orders.SingleAsync(o => o.Id == 1);
    Check(one.Status == Status.Paid && one.Currency == Currency.Eur && one.Shipped == Status.Shipped, "round trip");
    var two = await db.Orders.SingleAsync(o => o.Id == 2);
    Check(two.Shipped is null, "nullable null round trip");

    var paid = await db.Orders.Where(o => o.Status == Status.Paid).Select(o => o.Id).ToListAsync();
    Check(paid.SequenceEqual([1]), "equality predicate");
    var set = new[] { Status.Pending, Status.Shipped };
    var inSet = await db.Orders.Where(o => set.Contains(o.Status)).Select(o => o.Id).ToListAsync();
    Check(inSet.SequenceEqual([2]), "Contains predicate");

    var status = db.Model.FindEntityType(typeof(Order))!.FindProperty(nameof(Order.Status))!;
    var converter = status.GetValueConverter()!;
    Check(converter.ProviderClrType == typeof(int), "ByValue provider type");
    Check(db.Model.FindEntityType(typeof(Order))!.FindProperty(nameof(Order.Currency))!.GetValueConverter()!.ProviderClrType == typeof(string), "ByName provider type");

    try { converter.ConvertFromProvider(999); Check(false, "unknown value must throw"); }
    catch (InvalidOperationException) { Console.WriteLine("ok  unknown stored value throws InvalidOperationException"); }
}

Console.WriteLine("CONSUMER-OK");

static void Check(bool condition, string what)
{
    if (!condition) { Console.WriteLine("FAIL " + what); Environment.Exit(1); }
    Console.WriteLine("ok  " + what);
}

[OptimizedEnumEfCore(OptimizedEnumEfCoreStorage.ByValue)]
public sealed partial class Status : OptimizedEnum<Status, int>
{
    public static readonly Status Pending = new(1, nameof(Pending));
    public static readonly Status Paid = new(2, nameof(Paid));
    public static readonly Status Shipped = new(3, nameof(Shipped));
    private Status(int value, string name) : base(value, name) { }
}

[OptimizedEnumEfCore(OptimizedEnumEfCoreStorage.ByName)]
public sealed partial class Currency : OptimizedEnum<Currency, string>
{
    public static readonly Currency Usd = new("USD", nameof(Usd));
    public static readonly Currency Eur = new("EUR", nameof(Eur));
    private Currency(string value, string name) : base(value, name) { }
}

public sealed class Order
{
    public int Id { get; set; }
    public Status Status { get; set; } = Status.Pending;
    public Currency Currency { get; set; } = Currency.Usd;
    public Status? Shipped { get; set; }
}

public sealed class AppDb(DbContextOptions<AppDb> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    protected override void ConfigureConventions(ModelConfigurationBuilder builder) => builder.ConfigureOptimizedEnums();
}
