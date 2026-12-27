// Part of DotNetSolutionKit (https://dotskit.sawking.tech/). MIT License, Copyright (c) 2025 Vladimir Savkin.

using Hangfire.SqlServer;
using ST.DotNetSolutionKit.Samples.Capabilities.Persistence.Mssql;

namespace ST.DotNetSolutionKit.Samples.Capabilities.Background.Hangfire;

/// <summary>
/// Installs Hangfire's schema guard metadata and storage objects without starting a background job server.
/// </summary>
public static class HangfireSchemaInitializer
{
    // "Hangfire" in ASCII: one key for every service of the database.
    private const long HangfireInstallLockKey = 0x48616E6766697265;

    /// <summary>
    /// Ensures the Hangfire schema is owned by <paramref name="serviceName"/> and installs Hangfire's
    /// tables and objects into <paramref name="schemaName"/> under a database lock.
    /// </summary>
    public static void EnsureSchemaInstalled(string connectionString, string serviceName, string schemaName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceName);
        ArgumentException.ThrowIfNullOrWhiteSpace(schemaName);

        SqlServerPersistence.EnsureExclusiveSchema(connectionString, schemaName, serviceName, allowDdl: true);

        // Hangfire.SqlServer installs its tables in a transaction that deadlocks with another service
        // installing into the same database at the same moment, and gives up after three attempts, leaving
        // the service without a job server. The installs take turns under one lock for the whole database.
        var installLock = new SqlServerMigrationLock();
        using (var connection = installLock.Connect(connectionString))
        {
            var lockAcquired = false;
            try
            {
                installLock.Acquire(connection, HangfireInstallLockKey);
                lockAcquired = true;
                SqlServerObjectsInstaller.Install(connection, schemaName);
            }
            finally
            {
                if (lockAcquired)
                {
                    try
                    {
                        installLock.Release(connection, HangfireInstallLockKey);
                    }
                    catch
                    {
                        // Connection may already be broken; session close releases the application lock
                        // without masking the root installation failure.
                    }
                }
            }
        }
    }
}
