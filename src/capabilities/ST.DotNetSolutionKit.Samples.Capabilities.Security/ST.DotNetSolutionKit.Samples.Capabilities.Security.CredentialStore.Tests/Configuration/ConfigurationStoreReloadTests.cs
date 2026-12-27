using Microsoft.Extensions.Configuration;
using ST.DotNetSolutionKit.Samples.Common.Exceptions;
using ST.DotNetSolutionKit.Samples.Capabilities.Security.CredentialStore;
using NUnit.Framework;
using Shouldly;

namespace ST.DotNetSolutionKit.Samples.Capabilities.Security.CredentialStore.Tests.Configuration;

/// <summary>
/// A running service reads the store again: a changed value reaches configuration and raises its change
/// token, and a store that stops answering leaves the values as they were.
/// </summary>
[TestFixture]
public class ConfigurationStoreReloadTests
{
    private sealed class ChangingStore : IConfigurationStore
    {
        public Dictionary<string, string> Values { get; set; } = new() { ["Limits__PageSize"] = "50" };
        public bool Down { get; set; }

        public Task<IReadOnlyDictionary<string, string>> ReadAsync(string path, CancellationToken cancellationToken = default) =>
            Down
                ? throw new ConfigurationException("the store is down")
                : Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>(Values));
    }

    private static IEnumerable<string> Stores()
    {
        yield return "vault";
    }

    // ReloadSeconds is 0, so no timer runs and the test calls the reload itself.
    private static (IConfigurationRoot Configuration, ConfigurationStoreProvider Provider) Build(string storeKind, ChangingStore store)
    {
        var builder = new ConfigurationBuilder();
        if (storeKind == "vault")
        {
            builder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Vault:Address"] = "http://vault:8200", ["Vault:Token"] = "test-do-not-use", ["Vault:ReloadSeconds"] = "0",
            });
            builder.AddPlatformVaultConfiguration("orders", storeFactory: _ => store);
        }
        var configuration = builder.Build();
        return (configuration, configuration.Providers.OfType<ConfigurationStoreProvider>().Last());
    }

    [TestCaseSource(nameof(Stores))]
    public async Task A_value_changed_in_the_store_reaches_configuration_and_raises_the_token(string storeKind)
    {
        var store = new ChangingStore();
        var (configuration, provider) = Build(storeKind, store);
        using (configuration as IDisposable)
        {
            var raised = false;
            configuration.GetReloadToken().RegisterChangeCallback(_ => raised = true, null);

            store.Values["Limits__PageSize"] = "100";
            await provider.ReloadAsync();

            configuration["Limits:PageSize"].ShouldBe("100");
            raised.ShouldBeTrue();
        }
    }

    [TestCaseSource(nameof(Stores))]
    public async Task The_same_values_raise_nothing(string storeKind)
    {
        var store = new ChangingStore();
        var (configuration, provider) = Build(storeKind, store);
        using (configuration as IDisposable)
        {
            var raised = false;
            configuration.GetReloadToken().RegisterChangeCallback(_ => raised = true, null);

            await provider.ReloadAsync();

            raised.ShouldBeFalse();
        }
    }

    [TestCaseSource(nameof(Stores))]
    public async Task A_store_that_stops_answering_leaves_the_values_and_says_so(string storeKind)
    {
        var store = new ChangingStore();
        var (configuration, provider) = Build(storeKind, store);
        using (configuration as IDisposable)
        {
            store.Down = true;
            await provider.ReloadAsync();

            configuration["Limits:PageSize"].ShouldBe("50");
            configuration[ConfigurationStoreProvider.ReloadErrorKey].ShouldNotBeNull().ShouldContain("the store is down");
        }
    }

    [Test]
    public async Task ReloadFromTimerAsync_swallows_unexpected_faults_and_Dispose_disposes_store_once()
    {
        var store = new DisposableFaultingStore();
        using var provider = new ConfigurationStoreProvider(
            new TestStoreOptions { ServicePath = "/orders", Optional = true, ReloadSeconds = 0 },
            store);

        await Should.NotThrowAsync(() => provider.ReloadFromTimerAsync());

        provider.Dispose();
        provider.Dispose();

        store.DisposeCount.ShouldBe(1);
        await Should.NotThrowAsync(() => provider.ReloadFromTimerAsync());
    }


    [Test]
    public async Task VaultConfigurationStore_honours_an_already_cancelled_token()
    {
        var store = new VaultConfigurationStore(new VaultOptions
        {
            Address = "http://127.0.0.1:1",
            Token = "test-do-not-use",
        });
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => store.ReadAsync("orders", cts.Token));
    }

    private sealed class TestStoreOptions : ConfigurationStoreOptions
    {
        public override string SharedPath { get; set; } = "/";
        public override bool IsConfigured => true;
    }

    private sealed class DisposableFaultingStore : IConfigurationStore, IDisposable
    {
        public int DisposeCount { get; private set; }

        public Task<IReadOnlyDictionary<string, string>> ReadAsync(string path, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("unexpected failure");

        public void Dispose() => DisposeCount++;
    }

    private sealed class CountingStore(Action onRead) : IConfigurationStore
    {
        public Task<IReadOnlyDictionary<string, string>> ReadAsync(string path, CancellationToken cancellationToken = default)
        {
            onRead();
            return Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>());
        }
    }
}
