using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using MySql.Data.MySqlClient;
using TechChallengeWorkshop.Infrastructure.Persistence.Context;

namespace TechChallengeWorkshop.IntegrationTests;

// The suite applies migrations and writes data, so it only accepts the dedicated test database.
// Nothing here opens a connection: the checks only read the connection string
public static class TestDatabaseGuard
{
    public const string DatabaseName = "techchallenge_workshop_tests";

    // Returns the same connection string, so it can be checked before being stored or used
    public static string EnsureTestDatabase(string? connectionString)
    {
        // Same parser as the MySQL driver, so aliases and repeated keys resolve to the database it would open
        var database = new MySqlConnectionStringBuilder(connectionString ?? string.Empty).Database;

        // The message never includes the connection string, which holds the password
        if (!string.Equals(database, DatabaseName, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Integration tests only run against '{DatabaseName}', but the target database is '{database}'. " +
                "Nothing was changed. Check TEST_MYSQL_CONNECTION.");
        }

        return connectionString!;
    }

    // Checks the connection the API really received, whatever its configuration source.
    // It runs when the AppDbContext options are built, before the startup migrations can use them
    public static IServiceCollection AddTestDatabaseGuard(this IServiceCollection services) =>
        services.ConfigureDbContext<AppDbContext>(options =>
            EnsureTestDatabase(RelationalOptionsExtension.Extract(options.Options).ConnectionString));
}
