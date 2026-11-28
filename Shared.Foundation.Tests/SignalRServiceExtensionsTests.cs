using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shared.Foundation.Application.Interfaces.SignalR;
using Shared.Foundation.Extensions;
using Shared.Foundation.Infrastructure.SignalR;

namespace Shared.Foundation.Tests;

public sealed class SignalRServiceExtensionsTests
{
    [Test]
    public async Task AddSignalRWithPresenceTracking_UsesDefaultSettings_WhenProviderNotConfigured()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Environment"] = "development"
            }).Build();

        var services = new ServiceCollection();
        services.AddSignalRWithPresenceTracking(configuration);

        await Assert.That(services.Any(descriptor =>
            descriptor.ServiceType == typeof(IPresenceTracker)
            && descriptor.ImplementationType == typeof(PresenceTracker)
            && descriptor.Lifetime == ServiceLifetime.Singleton)).IsTrue();

        using var provider = services.BuildServiceProvider();
        var hubOptions = provider.GetRequiredService<IOptions<HubOptions>>().Value;

        await Assert.That(hubOptions.EnableDetailedErrors).IsTrue();
        await Assert.That(hubOptions.ClientTimeoutInterval).IsEqualTo(TimeSpan.FromSeconds(30));
        await Assert.That(hubOptions.HandshakeTimeout).IsEqualTo(TimeSpan.FromSeconds(15));
        await Assert.That(hubOptions.KeepAliveInterval).IsEqualTo(TimeSpan.FromSeconds(15));
        await Assert.That(hubOptions.MaximumReceiveMessageSize).IsEqualTo(1024 * 1024L);
    }

    [Test]
    public async Task AddSignalRWithPresenceTracking_Throws_WhenAzureProviderMissingConnectionString()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["SignalR:Provider"] = "Azure"
            }).Build();

        var services = new ServiceCollection();

        await Assert.That(() => services.AddSignalRWithPresenceTracking(configuration))
            .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task AddSignalRWithPresenceTracking_RegistersAzureProvider_WhenConnectionStringConfigured()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["SignalR:Provider"] = "Azure",
                ["ConnectionStrings:AzureSignalR"] = "Endpoint=https://example.service.signalr.net;AccessKey=fake-key;Version=1.0;",
                ["Environment"] = "production"
            }).Build();

        var services = new ServiceCollection();
        services.AddSignalRWithPresenceTracking(configuration);

        await Assert.That(services.Any(descriptor =>
            descriptor.ServiceType == typeof(IPresenceTracker)
            && descriptor.ImplementationType == typeof(PresenceTracker)
            && descriptor.Lifetime == ServiceLifetime.Singleton)).IsTrue();

        using var provider = services.BuildServiceProvider();
        var hubOptions = provider.GetRequiredService<IOptions<HubOptions>>().Value;

        await Assert.That(hubOptions.EnableDetailedErrors).IsFalse();
    }
}
