using System.Runtime.CompilerServices;
using ST.DotNetSolutionKit.Samples.Framework.Testing;

namespace ST.DotNetSolutionKit.Samples.Capabilities.Messaging.RabbitMQ.Tests;

/// <summary>Tells the shared test infrastructure that a skip here is NUnit's ignore.</summary>
internal static class TestSkipSetup
{
    [ModuleInitializer]
    internal static void UseNUnit() => TestSkip.Handler = Assert.Ignore;
}
