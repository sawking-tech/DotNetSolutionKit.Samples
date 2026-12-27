using ST.DotNetSolutionKit.Samples.Common.Application.Configuration;
using ST.DotNetSolutionKit.Samples.Capabilities.Security.CredentialStore;
namespace ST.DotNetSolutionKit.Samples.Billing.API.Setup;

internal static class ApplicationConfiguration
{
    public static IConfigurationBuilder SetupAppConfiguration(
        this IConfigurationBuilder builder, IHostEnvironment env, string[] args)
    {
        // Always base config
        builder.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);

        // Environment-specific configuration
        if (!string.IsNullOrWhiteSpace(env.EnvironmentName))
        {
            var envConfigFile = $"appsettings.{env.EnvironmentName}.json";
            builder.AddJsonFile(envConfigFile, optional: true, reloadOnChange: true);
        }

        // Secret files only for Local
        if (env.IsEnvironment("Local"))
        {
            builder.AddJsonFile("appsettings.Secrets.json", optional: true, reloadOnChange: true);
        }

        // Always connect environment variables (secrets, dynamic parameters)
        builder.AddEnvironmentVariables();

        // The same for Vault: the shared folder, then this service's, from the Vault section of
        // configuration; the token or the AppRole comes from environment variables, added above.
        builder.AddPlatformVaultConfiguration("billing", optional: env.IsEnvironment("Local"));

        // With the database switched off, what is stored in it goes off too: the job server, and the bus
        // when it delivers through the outbox.
        builder.AddDependencyOverrides(busNeedsDatabase: true);

        // A migrate-only run captures whether Hangfire was enabled, then disables background workers,
        // the bus and unrelated stores so a migration job needs only database access.
        builder.AddMigrateOnlyOverrides(args);

        return builder;
    }
}
