using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ST.DotNetSolutionKit.Samples.Capabilities.Persistence;
using ST.DotNetSolutionKit.Samples.Common.Application.Configuration;
using ST.DotNetSolutionKit.Samples.Common.Domain.Persistence;
using ST.DotNetSolutionKit.Samples.Common.Infrastructure.Configuration;
using ST.DotNetSolutionKit.Samples.Capabilities.Messaging.RabbitMQ;
using ST.DotNetSolutionKit.Samples.Common.Infrastructure.Persistence.EntityFramework;
using ST.DotNetSolutionKit.Samples.Capabilities.Background.Hangfire;
using ST.DotNetSolutionKit.Samples.Framework.DomainEvents;
using ST.DotNetSolutionKit.Samples.Capabilities.Persistence.Postgres;
using ST.DotNetSolutionKit.Samples.Capabilities.Analytics.ClickHouse;
using ST.DotNetSolutionKit.Samples.Capabilities.Persistence.Mongo;
using ST.DotNetSolutionKit.Samples.Capabilities.Persistence.S3;
using ST.DotNetSolutionKit.Samples.Orders.Application;
using ST.DotNetSolutionKit.Samples.Orders.Infrastructure.EntityFramework;
using ST.DotNetSolutionKit.Samples.Orders.Infrastructure.EntityFramework.DataSeeding;

namespace ST.DotNetSolutionKit.Samples.Orders.Infrastructure;

/// <summary>
/// Resolved migration execution settings for startup initialization and <c>--migrate-only</c>.
/// </summary>
public sealed record DatabaseMigrationPlan(
    bool ApplyOnStartup,
    bool VerifyApplied,
    bool SeedOnStartup,
    string ServiceName,
    string? MigrationConnectionString,
    string? HangfireMigrationConnectionString);

/// <summary>
/// Extensions for registering infrastructure services in DI container.
/// </summary>
[SuppressMessage("ReSharper", "UnusedMethodReturnValue.Local")]
public static partial class DependencyInjection
{
    /// <summary>The name of the configured database provider, used by health checks and logs.</summary>
    public const string DatabaseProviderName = PostgresPersistence.ProviderName;

    /// <summary>
    /// Register infrastructure services.
    /// </summary>
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services,
        IConfiguration configuration)
    {
        // What this run uses: Database, HangfireSettings and RabbitMq each have an Enabled switch.
        var switches = DependencySwitches.Read(configuration);
        var migrateOnly = MigrateOnlyMode.IsActive(configuration);

        services.AddOptions<DatabaseMigrationOptions>()
            .BindConfiguration(DatabaseMigrationOptions.SectionName);
        var migrations = configuration
            .GetSection(DatabaseMigrationOptions.SectionName)
            .Get<DatabaseMigrationOptions>() ?? new DatabaseMigrationOptions();
        var effectiveApplyOnStartup = migrateOnly || migrations.ApplyOnStartup;

        // Database
        string rawConnectionString = string.Empty;
        string connectionString;
        string? migrationConnectionString = null;
        string? hangfireMigrationConnectionString = null;
        string migrationRawConnectionString = string.Empty;
        string serviceName = typeof(DomainMarker).Namespace!;
        ResolvedDatabasePoolOptions? resolvedPool = null;
        if (switches.Database)
        {
            rawConnectionString = configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
            if (string.IsNullOrEmpty(rawConnectionString) && migrateOnly && !string.IsNullOrWhiteSpace(migrations.ConnectionString))
                rawConnectionString = migrations.ConnectionString;
            if (string.IsNullOrEmpty(rawConnectionString))
                throw new InvalidOperationException(
                    "Connection string 'DefaultConnection' not found. Set ConnectionStrings__DefaultConnection, " +
                    $"or run without a database: {DependencySwitches.DatabaseKey}=false.");

            services.AddOptions<DatabasePoolOptions>()
                .BindConfiguration(DatabasePoolOptions.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            services.AddSingleton(sp => sp.GetRequiredService<IOptions<DatabasePoolOptions>>().Value.Resolve());

            var poolOptions = configuration
                .GetSection(DatabasePoolOptions.SectionName)
                .Get<DatabasePoolOptions>() ?? new DatabasePoolOptions();
            Validator.ValidateObject(poolOptions, new ValidationContext(poolOptions), validateAllProperties: true);
            resolvedPool = poolOptions.Resolve();

            DatabasePoolMetrics.RecordConfiguredMaxPoolSize(
                serviceName, resolvedPool.Topology, resolvedPool.MaxPoolSize);

            migrationRawConnectionString = migrations.ResolveConnectionString(rawConnectionString);
            // One-shot startup migration connections keep MinPoolSize=0 so a separate ApplicationName
            // pool never pins idle connections for the lifetime of the process.
            var oneShotMigrationPool = resolvedPool with
            {
                MinPoolSize = 0,
                MaxPoolSize = Math.Min(resolvedPool.MaxPoolSize, 4),
            };
            connectionString = PostgresPersistence.ApplyPoolOptions(rawConnectionString, resolvedPool, serviceName);
            if (effectiveApplyOnStartup)
            {
                migrationConnectionString = PostgresPersistence.ApplyPoolOptions(
                    migrationRawConnectionString, oneShotMigrationPool, $"{serviceName}.migrations");
            }

            // 1. Guard for Main Database Schema
            PostgresPersistence.EnsureExclusiveSchema(
                effectiveApplyOnStartup ? migrationConnectionString! : connectionString,
                OrdersDbContext.DefaultSchemaName,
                serviceName,
                resolvedPool,
                allowDdl: effectiveApplyOnStartup);

            services.AddSingleton(sp => new DatabaseBackpressureInterceptor(
                sp.GetServices<IDbErrorClassifier>(),
                DatabaseProviderName,
                serviceName,
                resolvedPool.RetryAfterSeconds));
        }
        else
        {
            // The context stays registered so everything built on it still resolves; opening a
            // connection answers 503 instead.
            connectionString = SwitchedOffDatabase.ConnectionString;
        }

        // Domain events: handlers from the application layer, run in three phases around SaveChanges and
        // the transaction by the interceptors attached to the context below.
        services.AddDomainEvents(typeof(ApplicationMarker).Assembly);

        // AddDbContext, not the pool: interceptors resolved per scope (the domain events', the outbox's)
        // are not re-attached to a context handed back by the pool, and they would quietly do nothing.
        services.AddDbContext<OrdersDbContext>((sp, options) =>
        {
            options.UsePostgresDatabase(connectionString, OrdersDbContext.DefaultSchemaName);
            if (switches.Database)
                options.AddInterceptors(sp.GetRequiredService<DatabaseBackpressureInterceptor>());
            else
                options.UseSwitchedOffDatabase();
            options.ApplyDomainEventInterceptors(sp);
        });

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<OrdersDbContext>());

        // The bus, with the outbox in this service's schema: a message and the change that caused it
        // commit together. Consumers are found in this assembly.
        services.AddMessaging<OrdersDbContext>(
            configuration, "orders", typeof(InfrastructureMarker).Assembly);

        // Repositories

        // Database provider services: error classification, migration lock, outbox stats dialect,
        // case-insensitive search and short-id sequence generator
        services.AddPostgresPersistence<OrdersDbContext>();
        if (switches.Database)
            services.AddPostgresPoolAdvisor(connectionString);
        if (switches.Database)
        {
            services.AddSingleton<IHostedService>(sp => new DatabasePoolStartupCheck(
                sp.GetRequiredService<IDatabasePoolAdvisor>(),
                sp.GetRequiredService<IOptions<DatabasePoolOptions>>(),
                serviceName,
                sp.GetRequiredService<ILogger<DatabasePoolStartupCheck>>()));
        }

        // ClickHouse, the ClickHouse section: connections, the schema check, readiness
        services.AddClickHouse(configuration);

        // MongoDB, the MongoDB section: the client, the service's database, readiness
        services.AddMongoDB(configuration);

        // Object storage, the S3 section; S3:Enabled=false keeps nothing
        services.AddS3ObjectStorage(configuration);

        // Configurations
        services.AddInfrastructureConfiguration();

        // Background jobs, with their settings validated only when the job server runs. Off together
        // with the database: the database is their storage.
        var installHangfireInMigrateOnly = migrateOnly && MigrateOnlyMode.ShouldInstallHangfireSchema(configuration);
        if (resolvedPool is not null && (switches.Jobs || installHangfireInMigrateOnly))
        {
            var effectiveTopology = resolvedPool.Topology;
            var configuredWorkers = configuration
                .GetSection(HangfireSettings.SectionName)
                .Get<HangfireSettings>()?.WorkerCount;
            var effectiveWorkers = HangfireSettings.ResolveWorkerCount(configuredWorkers, effectiveTopology);
            var hangfireMaxPool = HangfireSettings.ComputeMaxPoolSize(resolvedPool.MaxPoolSize, effectiveWorkers);
            var hangfirePool = resolvedPool with
            {
                MaxPoolSize = hangfireMaxPool,
                MinPoolSize = Math.Min(resolvedPool.MinPoolSize, hangfireMaxPool),
            };

            var hangfireOneShotPool = hangfirePool with
            {
                MinPoolSize = 0,
                MaxPoolSize = Math.Min(hangfirePool.MaxPoolSize, 4),
            };

            if (installHangfireInMigrateOnly)
            {
                hangfireMigrationConnectionString = PostgresPersistence.ApplyPoolOptions(
                    migrationRawConnectionString, hangfireOneShotPool, $"{serviceName}.hangfire.migrations");
            }
            else if (switches.Jobs)
            {
                services.AddValidatedOptions<IHangfireSettings, HangfireSettings>(HangfireSettings.SectionName);
                services.PostConfigure<HangfireSettings>(settings =>
                    settings.WorkerCount ??= HangfireSettings.DefaultWorkerCount(effectiveTopology));

                var hangfireConnectionString = PostgresPersistence.ApplyPoolOptions(
                    rawConnectionString, hangfirePool, $"{serviceName}.hangfire");
                string? hangfireStartupMigrationConn = migrations.ApplyOnStartup
                    && !string.IsNullOrWhiteSpace(migrations.ConnectionString)
                    ? PostgresPersistence.ApplyPoolOptions(
                        migrationRawConnectionString, hangfireOneShotPool, $"{serviceName}.hangfire.migrations")
                    : null;

                services.AddHangfireJobs(
                    hangfireConnectionString,
                    serviceName,
                    $"{OrdersDbContext.DefaultSchemaName}_hangfire",
                    applyMigrationsOnStartup: migrations.ApplyOnStartup,
                    migrationConnectionString: hangfireStartupMigrationConn);
            }
        }

        services.AddSingleton(new DatabaseMigrationPlan(
            migrations.ApplyOnStartup,
            migrations.VerifyApplied,
            migrations.SeedOnStartup,
            serviceName,
            effectiveApplyOnStartup ? migrationConnectionString : null,
            hangfireMigrationConnectionString));

        // Data Seeding
        services.AddScoped<DataSeeder>();

        return services;
    }

    /// <summary>
    /// Register and validate infrastructure configuration settings.
    /// </summary>
    /// <param name="services">Service collection.</param>
    private static void AddInfrastructureConfiguration(this IServiceCollection services)
    {
        services.AddValidatedOptions<ICorsSettings, CorsSettings>(CorsSettings.SectionName);
    }

    /// <summary>
    /// Helper method to register validated options with interface.
    /// </summary>
    private static IServiceCollection AddValidatedOptions<TInterface, TSettings>(
        this IServiceCollection services,
        string sectionName)
        where TInterface : class
        where TSettings : class, TInterface, new()
    {
        services.AddOptions<TSettings>()
            .BindConfiguration(sectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<TInterface>(sp =>
            sp.GetRequiredService<IOptions<TSettings>>().Value);

        return services;
    }
}
