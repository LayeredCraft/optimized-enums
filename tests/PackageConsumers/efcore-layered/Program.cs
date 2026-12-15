using System;
using Domain;
using LayeredCraft.OptimizedEnums.EFCore;
using Microsoft.EntityFrameworkCore;

var options = new DbContextOptionsBuilder<AppDb>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
await using (var db = new AppDb(options))
{
    db.Orders.Add(new Order { Id = 1, Status = OrderStatus.Paid });
    await db.SaveChangesAsync();
}

await using (var db = new AppDb(options))
{
    var order = await db.Orders.SingleAsync();
    if (order.Status != OrderStatus.Paid) { Console.WriteLine("FAIL round trip"); return 1; }
    Console.WriteLine("ok  round trip across assemblies");
}

// What an EF Core compiled model emits: direct construction of the generated converter from another assembly.
var converter = new OrderStatusValueConverter();
if (converter.ConvertToProvider(OrderStatus.Pending) is not 1) { Console.WriteLine("FAIL converter"); return 1; }
Console.WriteLine("ok  public generated converter usable across assemblies");

Console.WriteLine("CONSUMER-OK");
return 0;

public sealed class AppDb(DbContextOptions<AppDb> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    protected override void ConfigureConventions(ModelConfigurationBuilder builder) => builder.ConfigureOptimizedEnums();
}
