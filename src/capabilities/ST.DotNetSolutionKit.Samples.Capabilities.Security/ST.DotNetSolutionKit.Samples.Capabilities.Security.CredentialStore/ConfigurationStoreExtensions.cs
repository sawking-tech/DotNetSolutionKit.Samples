using Microsoft.Extensions.Configuration;

namespace ST.DotNetSolutionKit.Samples.Capabilities.Security.CredentialStore;

/// <summary>
/// Adds the configuration store to a service's configuration.
/// </summary>
public static class ConfigurationStoreExtensions
{

    /// <summary>
    /// Reads the shared path and this service's path from HashiCorp Vault, on top of whatever was
    /// configured before: the same order and rules as <see cref="AddPlatformConfiguration"/>, with the
    /// <c>Vault</c> section.
    /// </summary>
    /// <param name="builder">The configuration being built.</param>
    /// <param name="servicePath">This service's secret, for example <c>auth</c>.</param>
    /// <param name="optional">Whether the service may start without the store; see <see cref="ConfigurationStoreOptions.Optional"/>.</param>
    /// <param name="storeFactory">Overrides how the store is created. Used by tests.</param>
    public static IConfigurationBuilder AddPlatformVaultConfiguration(
        this IConfigurationBuilder builder,
        string servicePath,
        bool optional = false,
        Func<VaultOptions, IConfigurationStore>? storeFactory = null) =>
        builder.AddConfigurationStore(VaultOptions.SectionName, servicePath, optional,
            new VaultOptions(), storeFactory ?? (options => new VaultConfigurationStore(options)));

    private static IConfigurationBuilder AddConfigurationStore<TOptions>(
        this IConfigurationBuilder builder,
        string sectionName,
        string servicePath,
        bool optional,
        TOptions options,
        Func<TOptions, IConfigurationStore> storeFactory)
        where TOptions : ConfigurationStoreOptions
    {
        options.ServicePath = servicePath;
        options.Optional = optional;

        // Build only the preceding non-store sources so adding multiple stores never loads earlier
        // stores twice, starts duplicate reload timers, or disposes caller-owned test stores early.
        var bootstrap = new ConfigurationBuilder();
        foreach (var (key, value) in builder.Properties)
            bootstrap.Properties[key] = value;
        foreach (var source in builder.Sources)
        {
            if (source is not ConfigurationStoreSource)
                bootstrap.Add(source);
        }

        var config = bootstrap.Build();
        using (config as IDisposable)
            config.GetSection(sectionName).Bind(options);

        if (!options.Enabled)
        {
            return builder;
        }

        // Bind() does not overwrite with an empty value, so a path supplied by configuration wins over the
        // argument only when it was actually set.
        if (string.IsNullOrWhiteSpace(options.ServicePath))
        {
            options.ServicePath = servicePath;
        }

        return builder.Add(new ConfigurationStoreSource(options, () => storeFactory(options)));
    }
}
