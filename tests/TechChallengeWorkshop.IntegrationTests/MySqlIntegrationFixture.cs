using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Infrastructure.Persistence.Context;

namespace TechChallengeWorkshop.IntegrationTests;

[CollectionDefinition("MySQL integration tests")]
public sealed class MySqlIntegrationCollection : ICollectionFixture<MySqlIntegrationFixture>
{
    public const string Name = "MySQL integration tests";
}

public sealed class MySqlIntegrationFixture : IAsyncLifetime
{
    private readonly DbContextOptions<AppDbContext> _options;

    public string ConnectionString { get; }

    public MySqlIntegrationFixture()
    {
        var connectionString = Environment.GetEnvironmentVariable("TEST_MYSQL_CONNECTION");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Set TEST_MYSQL_CONNECTION to a dedicated MySQL test database before running integration tests.");
        }

        // Before any connection: InitializeAsync, which applies the migrations, only runs if this passes
        ConnectionString = TestDatabaseGuard.EnsureTestDatabase(connectionString);

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder
            .UseMySQL(connectionString)
            .UseSnakeCaseNamingConvention();

        _options = optionsBuilder.Options;
    }

    public AppDbContext CreateContext() => new(_options);

    public async Task InitializeAsync()
    {
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;
}
