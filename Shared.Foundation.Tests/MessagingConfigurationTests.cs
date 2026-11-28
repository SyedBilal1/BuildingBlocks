using System.Reflection;
using System.Text.Json;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Foundation.Extensions;
using Shared.Foundation.Infrastructure.Messaging;

namespace Shared.Foundation.Tests;

public sealed class MessagingConfigurationTests
{
    [Test]
    public async Task ResolveQueueName_AppliesEndpointPrefixExactlyOnce()
    {
        var options = new MessageBusOptions { EndpointPrefix = "orders" };
        await Assert.That(options.ResolveQueueName("fulfilment")).IsEqualTo("orders-fulfilment");
        await Assert.That(options.ResolveQueueName("orders-fulfilment")).IsEqualTo("orders-fulfilment");
    }

    [Test]
    public async Task ResolveQueueName_NormalizesQueueAddress()
    {
        var options = new MessageBusOptions { EndpointPrefix = "billing" };
        await Assert.That(options.ResolveQueueName("queue:invoice-results")).IsEqualTo("billing-invoice-results");
    }

    [Test]
    public async Task ResolveQueueName_WithoutPrefix_PreservesLogicalName()
    {
        var options = new MessageBusOptions();
        await Assert.That(options.ResolveQueueName("invoice-results")).IsEqualTo("invoice-results");
    }

    [Test]
    public async Task AddMessageBus_AzureServiceBus_UsesOpenSourceMassTransitV8WithoutCommercialLicense()
    {
        var massTransitAssembly = typeof(IBus).Assembly;
        var version = massTransitAssembly.GetName().Version;
        var company = massTransitAssembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? string.Empty;

        await Assert.That(version).IsNotNull();
        await Assert.That(version!.Major).IsEqualTo(8);
        await Assert.That(company.Contains("Massient", StringComparison.OrdinalIgnoreCase)).IsFalse();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["MessageBus:Transport"] = "AzureServiceBus",
                ["MessageBus:ConnectionString"] = "Endpoint=sb://fixture.servicebus.windows.net/;SharedAccessKeyName=test;SharedAccessKey=fixture-only;",
                ["MessageBus:EndpointPrefix"] = "local",
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMessageBus(configuration);

        await using var provider = services.BuildServiceProvider();
        var busControl = provider.GetRequiredService<IBusControl>();
        var probeJson = JsonSerializer.Serialize(busControl.GetProbeResult());

        await Assert.That(probeJson.Contains("fixture.servicebus.windows.net", StringComparison.OrdinalIgnoreCase)).IsTrue();
    }
}
