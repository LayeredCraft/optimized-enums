using Amazon.DynamoDBv2.Model;
using Microsoft.EntityFrameworkCore;

namespace LayeredCraft.OptimizedEnums.EFCore.DynamoDb.Tests;

public sealed class DynamoDbEnumTests(DynamoFixture fixture) : IClassFixture<DynamoFixture>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string NewGroup() => Guid.NewGuid().ToString("N");

    private async Task<Dictionary<string, AttributeValue>> RawAsync(string pk)
    {
        var response = await fixture.Client.GetItemAsync(
            new GetItemRequest { TableName = "Orders", Key = new() { ["pk"] = new AttributeValue { S = pk } }, ConsistentRead = true }, Ct);
        return response.Item;
    }

    [Fact]
    public async Task Scalar_by_value_and_by_name_round_trip_and_are_stored_as_expected()
    {
        var pk = NewGroup();
        await using (var db = fixture.CreateContext())
        {
            db.Orders.Add(new Order { Pk = pk, Group = pk, Status = OrderStatus.Paid, Currency = Currency.Eur });
            await db.SaveChangesAsync(Ct);
        }

        var raw = await RawAsync(pk);
        raw["status"].N.Should().Be("2");   // ByValue: the int value
        raw["currency"].S.Should().Be("Eur"); // ByName: the member name

        await using var read = fixture.CreateContext();
        var loaded = await read.Orders.SingleAsync(o => o.Pk == pk, Ct);
        loaded.Status.Should().BeSameAs(OrderStatus.Paid);
        loaded.Currency.Should().BeSameAs(Currency.Eur);
    }

    [Fact]
    public async Task Nullable_enum_round_trips_null_and_non_null()
    {
        var withValue = NewGroup();
        var withNull = NewGroup();
        await using (var db = fixture.CreateContext())
        {
            db.Orders.Add(new Order { Pk = withValue, Group = withValue, OptionalStatus = OrderStatus.Shipped });
            db.Orders.Add(new Order { Pk = withNull, Group = withNull, OptionalStatus = null });
            await db.SaveChangesAsync(Ct);
        }

        await using var read = fixture.CreateContext();
        (await read.Orders.SingleAsync(o => o.Pk == withValue, Ct)).OptionalStatus.Should().BeSameAs(OrderStatus.Shipped);
        (await read.Orders.SingleAsync(o => o.Pk == withNull, Ct)).OptionalStatus.Should().BeNull();
    }

    [Fact]
    public async Task Enums_inside_complex_property_and_complex_collection_round_trip()
    {
        var pk = NewGroup();
        await using (var db = fixture.CreateContext())
        {
            db.Orders.Add(new Order
            {
                Pk = pk,
                Group = pk,
                Ship = new Address { City = "Rome", Currency = Currency.Eur },
                Lines = [new Line { Sku = "a", Status = OrderStatus.Paid }, new Line { Sku = "b", Status = OrderStatus.Shipped }],
            });
            await db.SaveChangesAsync(Ct);
        }

        var raw = await RawAsync(pk);
        raw["ship"].M["currency"].S.Should().Be("Eur");
        raw["lines"].L.Select(l => l.M["status"].N).Should().Equal("2", "3");

        await using var read = fixture.CreateContext();
        var loaded = await read.Orders.SingleAsync(o => o.Pk == pk, Ct);
        loaded.Ship.Currency.Should().BeSameAs(Currency.Eur);
        loaded.Lines.Select(l => l.Status).Should().Equal(OrderStatus.Paid, OrderStatus.Shipped);
    }

    [Fact]
    public async Task Predicates_on_enum_properties_translate_and_filter_server_side()
    {
        var group = NewGroup();
        await using (var db = fixture.CreateContext())
        {
            db.Orders.Add(new Order { Pk = group + "1", Group = group, Status = OrderStatus.Pending, Currency = Currency.Usd });
            db.Orders.Add(new Order { Pk = group + "2", Group = group, Status = OrderStatus.Paid, Currency = Currency.Eur, OptionalStatus = OrderStatus.Shipped });
            db.Orders.Add(new Order { Pk = group + "3", Group = group, Status = OrderStatus.Shipped, Currency = Currency.Eur });
            await db.SaveChangesAsync(Ct);
        }

        await using var read = fixture.CreateContext();
        var paid = OrderStatus.Paid;
        var set = new[] { OrderStatus.Pending, OrderStatus.Shipped };

        (await read.Orders.AllowScan().Where(o => o.Group == group && o.Status == paid).Select(o => o.Pk).ToListAsync(Ct))
            .Should().Equal(group + "2");
        (await read.Orders.AllowScan().Where(o => o.Group == group && o.Status != paid).Select(o => o.Pk).ToListAsync(Ct))
            .Should().BeEquivalentTo([group + "1", group + "3"]);
        (await read.Orders.AllowScan().Where(o => o.Group == group && set.Contains(o.Status)).Select(o => o.Pk).ToListAsync(Ct))
            .Should().BeEquivalentTo([group + "1", group + "3"]);
        (await read.Orders.AllowScan().Where(o => o.Group == group && o.Currency == Currency.Eur).Select(o => o.Pk).ToListAsync(Ct))
            .Should().BeEquivalentTo([group + "2", group + "3"]);
        (await read.Orders.AllowScan().Where(o => o.Group == group && o.OptionalStatus == OrderStatus.Shipped).Select(o => o.Pk).ToListAsync(Ct))
            .Should().Equal(group + "2");
        (await read.Orders.AllowScan().Where(o => o.Group == group && o.OptionalStatus == null).Select(o => o.Pk).ToListAsync(Ct))
            .Should().BeEquivalentTo([group + "1", group + "3"]);
    }

    private async Task<string> SeedValidOrderAsync()
    {
        var pk = NewGroup();
        await using var db = fixture.CreateContext();
        db.Orders.Add(new Order { Pk = pk, Group = pk, Status = OrderStatus.Paid, Currency = Currency.Eur });
        await db.SaveChangesAsync(Ct);
        return pk;
    }

    private Task CorruptAsync(string pk, string attribute, AttributeValue value)
        => fixture.Client.UpdateItemAsync(new UpdateItemRequest
        {
            TableName = "Orders",
            Key = new() { ["pk"] = new AttributeValue { S = pk } },
            UpdateExpression = "SET #a = :v",
            ExpressionAttributeNames = new() { ["#a"] = attribute },
            ExpressionAttributeValues = new() { [":v"] = value },
        }, Ct);

    [Fact]
    public async Task Unknown_stored_value_fails_materialization_with_a_clear_error()
    {
        var pk = await SeedValidOrderAsync();
        await CorruptAsync(pk, "status", new AttributeValue { N = "999" });

        await using var read = fixture.CreateContext();
        var act = async () => await read.Orders.SingleAsync(o => o.Pk == pk, Ct);
        var ex = (await act.Should().ThrowAsync<Exception>()).Which;
        Flatten(ex).Should().Contain("999").And.Contain("OrderStatus");
    }

    [Fact]
    public async Task Unknown_stored_name_fails_materialization_with_a_clear_error()
    {
        var pk = await SeedValidOrderAsync();
        await CorruptAsync(pk, "currency", new AttributeValue { S = "Nope" });

        await using var read = fixture.CreateContext();
        var act = async () => await read.Orders.SingleAsync(o => o.Pk == pk, Ct);
        var ex = (await act.Should().ThrowAsync<Exception>()).Which;
        Flatten(ex).Should().Contain("Nope").And.Contain("Currency");
    }

    [Fact]
    public async Task Unknown_stored_value_inside_a_complex_collection_fails_materialization()
    {
        var pk = NewGroup();
        await using (var db = fixture.CreateContext())
        {
            db.Orders.Add(new Order { Pk = pk, Group = pk, Lines = [new Line { Sku = "a", Status = OrderStatus.Paid }] });
            await db.SaveChangesAsync(Ct);
        }

        await CorruptAsync(pk, "lines", new AttributeValue
        {
            L = [new AttributeValue { M = new() { ["sku"] = new AttributeValue { S = "a" }, ["status"] = new AttributeValue { N = "42" } } }],
        });

        await using var read = fixture.CreateContext();
        var act = async () => await read.Orders.SingleAsync(o => o.Pk == pk, Ct);
        var ex = (await act.Should().ThrowAsync<Exception>()).Which;
        Flatten(ex).Should().Contain("42").And.Contain("OrderStatus");
    }

    private static string Flatten(Exception ex)
    {
        var parts = new List<string>();
        for (var current = ex; current is not null; current = current.InnerException!)
        {
            parts.Add(current.GetType().Name + ": " + current.Message);
            if (current.InnerException is null)
                break;
        }

        return string.Join(" | ", parts);
    }
}
