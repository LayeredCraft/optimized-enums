using Amazon.DynamoDBv2;
using Amazon.Runtime;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Testcontainers.DynamoDb;

namespace LayeredCraft.OptimizedEnums.EFCore.DynamoDb.Tests;

public sealed class DynamoFixture : IAsyncLifetime
{
    private readonly DynamoDbContainer _container = new DynamoDbBuilder("amazon/dynamodb-local:3.3.0").Build();

    public IAmazonDynamoDB Client { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        Client = new AmazonDynamoDBClient(
            new BasicAWSCredentials("test", "test"),
            new AmazonDynamoDBConfig { ServiceURL = _container.GetConnectionString() });

        await using var db = CreateContext();
        await db.Database.EnsureCreatedAsync();
    }

    public OrdersDb CreateContext()
        => new(new DbContextOptionsBuilder<OrdersDb>()
            .UseDynamo(o => o.DynamoDbClient(Client))
            .ConfigureWarnings(w => w.Ignore(CoreEventId.ManyServiceProvidersCreatedWarning))
            .Options);

    public async ValueTask DisposeAsync()
    {
        Client?.Dispose();
        await _container.DisposeAsync();
    }
}
