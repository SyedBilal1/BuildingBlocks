using MassTransit;
using Azure.Identity;
using Shared.Foundation.Infrastructure.Messaging;

namespace Shared.Foundation.Extensions;

/// <summary>
/// Extension methods for registering the MassTransit-backed message bus.
/// </summary>
public static class MessagingServiceExtensions
{
    /// <summary>
    /// Registers MassTransit and the <see cref="IMessageBus"/> abstraction.
    /// Production and local-development services configure Azure Service Bus. The
    /// in-memory transport remains available only for isolated tests.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Application configuration (binds the "MessageBus" section).</param>
    /// <param name="configure">
    /// Optional callback giving the caller full control over MassTransit registration
    /// (consumers and endpoint definitions). Transport selection remains configuration-driven.
    /// </param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddMessageBus(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<IBusRegistrationConfigurator>? configure = null)
    {
        var options = configuration.GetSection(MessageBusOptions.SectionName).Get<MessageBusOptions>() ?? new MessageBusOptions();
        services.Configure<MessageBusOptions>(configuration.GetSection(MessageBusOptions.SectionName));
        services.Configure<MassTransitHostOptions>(hostOptions =>
        {
            hostOptions.WaitUntilStarted = true;
            hostOptions.StartTimeout = TimeSpan.FromSeconds(30);
            hostOptions.StopTimeout = TimeSpan.FromSeconds(30);
        });

        services.AddMassTransit(busConfigurator =>
        {
            configure?.Invoke(busConfigurator);
            var formatter = new KebabCaseEndpointNameFormatter(options.EndpointPrefix?.Trim().Trim('-') ?? string.Empty, false);

            if (string.Equals(options.Transport, "AzureServiceBus", StringComparison.OrdinalIgnoreCase))
            {
                busConfigurator.UsingAzureServiceBus((context, cfg) =>
                {
                    if (!string.IsNullOrWhiteSpace(options.ConnectionString))
                        cfg.Host(options.ConnectionString);
                    else if (!string.IsNullOrWhiteSpace(options.FullyQualifiedNamespace))
                        cfg.Host(new Uri($"sb://{options.FullyQualifiedNamespace.Trim().TrimEnd('/')}/"), host => host.TokenCredential = new DefaultAzureCredential());
                    else
                        throw new InvalidOperationException("MessageBus requires ConnectionString or FullyQualifiedNamespace for AzureServiceBus.");

                    cfg.ConfigureEndpoints(context, formatter);
                });
            }
            else if (string.Equals(options.Transport, "InMemory", StringComparison.OrdinalIgnoreCase))
            {
                busConfigurator.UsingInMemory((context, cfg) => cfg.ConfigureEndpoints(context, formatter));
            }
            else throw new InvalidOperationException($"Unsupported MessageBus transport '{options.Transport}'.");
        });

        services.AddScoped<IMessageBus, MassTransitMessageBus>();

        return services;
    }
}
