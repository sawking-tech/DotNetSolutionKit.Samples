using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ST.DotNetSolutionKit.Samples.Capabilities.Persistence.Postgres;

namespace ST.DotNetSolutionKit.Samples.Framework.Testing;

/// <summary>
/// The provider of the solution's database, for a context a unit test builds without connecting to it:
/// the model and the SQL it would send are the provider's own.
/// </summary>
public static class TestDatabase
{
    public static DbContextOptionsBuilder<TContext> UseSolutionDatabase<TContext>(
        this DbContextOptionsBuilder<TContext> builder, string connectionString)
        where TContext : DbContext
    {
        builder.UsePostgresDatabase(connectionString);
        return builder;
    }

    /// <summary>
    /// Registers the solution database provider's persistence services (error classifier, migration lock,
    /// outbox dialect, case-insensitive search and short-id generator) for <typeparamref name="TContext"/>.
    /// </summary>
    public static IServiceCollection AddSolutionDatabasePersistence<TContext>(this IServiceCollection services)
        where TContext : DbContext
    {
        return services.AddPostgresPersistence<TContext>();
    }
}
