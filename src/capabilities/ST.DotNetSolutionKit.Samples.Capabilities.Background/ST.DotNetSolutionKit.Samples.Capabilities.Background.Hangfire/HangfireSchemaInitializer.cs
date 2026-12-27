// Part of DotNetSolutionKit (https://dotskit.sawking.tech/). MIT License, Copyright (c) 2025 Vladimir Savkin.

using Hangfire.PostgreSql;
using ST.DotNetSolutionKit.Samples.Capabilities.Persistence;
using ST.DotNetSolutionKit.Samples.Capabilities.Persistence.Postgres;
using Npgsql;

namespace ST.DotNetSolutionKit.Samples.Capabilities.Background.Hangfire;

/// <summary>
/// Installs Hangfire's schema guard metadata and storage objects without starting a background job server.
/// </summary>
public static class HangfireSchemaInitializer
{
    /// <summary>
    /// Ensures the Hangfire schema is owned by <paramref name="serviceName"/> and installs Hangfire's
    /// tables and objects into <paramref name="schemaName"/> under a database lock.
    /// </summary>
    public static void EnsureSchemaInstalled(string connectionString, string serviceName, string schemaName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceName);
        ArgumentException.ThrowIfNullOrWhiteSpace(schemaName);

        PostgresPersistence.EnsureExclusiveSchema(connectionString, schemaName, serviceName, allowDdl: true);

        var installLock = new PostgresMigrationLock();
        var lockKey = MigrationLockKey.Compute($"hangfire-install:{schemaName}");
        using (var connection = installLock.Connect(connectionString))
        {
            var lockAcquired = false;
            try
            {
                installLock.Acquire(connection, lockKey);
                lockAcquired = true;
                PostgreSqlObjectsInstaller.Install((NpgsqlConnection)connection, schemaName);
            }
            finally
            {
                if (lockAcquired)
                {
                    try
                    {
                        installLock.Release(connection, lockKey);
                    }
                    catch
                    {
                        // Connection may already be broken; session close releases the advisory lock
                        // without masking the root installation failure.
                    }
                }
            }
        }
    }
}
