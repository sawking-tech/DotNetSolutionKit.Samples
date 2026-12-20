using Microsoft.EntityFrameworkCore;
using Npgsql;
using ST.DotNetSolutionKit.Samples.Common.Tests;
using ST.DotNetSolutionKit.Samples.Framework.Testing.Integration;

namespace ST.DotNetSolutionKit.Samples.Capabilities.Messaging.RabbitMQ.Tests.Integration;

[TestFixture]
[Category(TestCategories.Integration)]
public sealed class PostgresOutboxLiveDeliveryTests : OutboxLiveDeliveryTests
{
    protected override async Task<string> CreateDatabaseAsync(string name)
    {
        var admin = Postgres.ConnectionString();
        await using (var connection = new NpgsqlConnection(admin))
        {
            await connection.OpenAsync();
            await new NpgsqlCommand($"CREATE DATABASE \"{name}\"", connection).ExecuteNonQueryAsync();
        }

        return new NpgsqlConnectionStringBuilder(admin) { Database = name }.ToString();
    }

    protected override async Task DropDatabaseAsync(string name)
    {
        var admin = Postgres.ConnectionString();
        using (var pooled = new NpgsqlConnection(new NpgsqlConnectionStringBuilder(admin) { Database = name }.ToString()))
            NpgsqlConnection.ClearPool(pooled);

        await using var connection = new NpgsqlConnection(admin);
        await connection.OpenAsync();
        await new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)", connection).ExecuteNonQueryAsync();
    }

    protected override void ConfigureDatabase(DbContextOptionsBuilder options, string connection) =>
        options.UseNpgsql(connection);
}
