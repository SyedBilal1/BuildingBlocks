using System.Reflection;
using System.Text.Json;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Foundation.Application.Contracts.DependencyGraph;
using Shared.Foundation.Extensions;
using Shared.Foundation.Infrastructure.Messaging;

namespace Shared.Foundation.Tests;

public sealed class DependencyGraphMessagingContractsTests
{
    [Test]
    public async Task ResolveQueueName_AppliesEndpointPrefixExactlyOnce()
    {
        var options = new MessageBusOptions { EndpointPrefix = "taps-dependencygraph" };
        await Assert.That(options.ResolveQueueName("recalculation")).IsEqualTo("taps-dependencygraph-recalculation");
        await Assert.That(options.ResolveQueueName("taps-dependencygraph-recalculation")).IsEqualTo("taps-dependencygraph-recalculation");
    }

    [Test]
    public async Task ResolveQueueName_NormalizesQueueAddress()
    {
        var options = new MessageBusOptions { EndpointPrefix = "taps-pricing" };
        await Assert.That(options.ResolveQueueName("queue:dependency-results")).IsEqualTo("taps-pricing-dependency-results");
    }

    [Test]
    public async Task ResolveQueueName_WithoutPrefix_PreservesLogicalName()
    {
        var options = new MessageBusOptions();
        await Assert.That(options.ResolveQueueName("dependency-results")).IsEqualTo("dependency-results");
    }

    [Test]
    public async Task CalculationEnvelope_RoundTripsContextAndPayload()
    {
        using var payloadDocument = JsonDocument.Parse("{\"values\":[1,2,3]}");
        var request = new DependencyCalculationInputResponseV1
        {
            Context = new DependencyCalculationContextV1
            {
                RunId = Guid.NewGuid(), StepId = Guid.NewGuid(), CorrelationId = Guid.NewGuid(),
                PrgPkgId = 42, NodeId = "Assumptions.Trends",
                CalculationId = "assumptions.trends.compute-fits", StaleGeneration = 7,
                Scope = new Dictionary<string, string> { ["prg_pkg_id"] = "42" }
            },
            ContractVersion = "1.0", SourceVersion = "source-v3",
            Payload = payloadDocument.RootElement.Clone()
        };

        var restored = JsonSerializer.Deserialize<DependencyCalculationInputResponseV1>(JsonSerializer.Serialize(request));

        await Assert.That(restored).IsNotNull();
        await Assert.That(restored!.Context.PrgPkgId).IsEqualTo(42);
        await Assert.That(restored.Context.StaleGeneration).IsEqualTo(7);
        await Assert.That(restored.SourceVersion).IsEqualTo("source-v3");
        await Assert.That(restored.Payload.GetProperty("values").GetArrayLength()).IsEqualTo(3);
    }

    [Test]
    public async Task ConfigurationPublishedV1_RoundTripsAllTriggerBindings()
    {
        var snapshot = new DependencyGraphConfigurationPublishedV1
        {
            Checksum = "abc123",
            Version = 5,
            Nodes =
            [
                new DependencyGraphNodeTriggerConfig
                {
                    NodeId = "PricingConfiguration.RatingLayerConfiguration",
                    SourceBindings =
                    [
                        new DependencyGraphSourceBindingTriggerConfig
                        {
                            Table = "op_rating_layer",
                            Triggers =
                            [
                                new DependencyGraphColumnTriggerConfig
                                {
                                    Name = "RiskLimit",
                                    Column = "risk_lmt",
                                    Aliases = ["riskLimit"],
                                },
                                new DependencyGraphColumnTriggerConfig
                                {
                                    Name = "Active",
                                    Column = "active_flg",
                                    Aliases = ["active"],
                                },
                            ],
                        },
                    ],
                },
            ],
        };

        var json = JsonSerializer.Serialize(snapshot, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var restored = JsonSerializer.Deserialize<DependencyGraphConfigurationPublishedV1>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        await Assert.That(restored).IsNotNull();
        await Assert.That(restored!.Checksum).IsEqualTo("abc123");
        await Assert.That(restored.Version).IsEqualTo(5);
        await Assert.That(restored.Nodes.Count).IsEqualTo(1);
        await Assert.That(restored.Nodes[0].NodeId).IsEqualTo("PricingConfiguration.RatingLayerConfiguration");
        await Assert.That(restored.Nodes[0].SourceBindings[0].Triggers.Count).IsEqualTo(2);
        await Assert.That(restored.Nodes[0].SourceBindings[0].Triggers[0].Name).IsEqualTo("RiskLimit");
        await Assert.That(restored.Nodes[0].SourceBindings[0].Triggers[1].Name).IsEqualTo("Active");
        await Assert.That(restored.Nodes[0].SourceBindings[0].Triggers[0].Aliases).Contains("riskLimit");
    }

    [Test]
    public async Task ConfigurationRequestV1_RoundTripsRequestingServiceId()
    {
        var request = new DependencyGraphConfigurationRequestV1
        {
            RequestingServiceId = "TAPS.Pricing",
        };

        var json = JsonSerializer.Serialize(request, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var restored = JsonSerializer.Deserialize<DependencyGraphConfigurationRequestV1>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        await Assert.That(restored).IsNotNull();
        await Assert.That(restored!.RequestingServiceId).IsEqualTo("TAPS.Pricing");
        await Assert.That(restored.RequestId).IsNotEqualTo(Guid.Empty);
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
