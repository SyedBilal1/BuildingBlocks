using Microsoft.Azure.SignalR;

namespace Shared.Foundation.Extensions;

/// <summary>
/// Extension methods for configuring SignalR services
/// </summary>
public static class SignalRServiceExtensions
{
    /// <summary>
    /// Registers SignalR with all required dependencies.
    /// Includes presence tracking and optional configuration for production scenarios.
    /// </summary>
    public static IServiceCollection AddSignalRWithPresenceTracking(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<Microsoft.AspNetCore.SignalR.HubOptions>? configureOptions = null)
    {
        services.TryAddSingleton<IPresenceTracker, PresenceTracker>();

        var provider = configuration["SignalR:Provider"];
        if (string.Equals(provider, "azure", StringComparison.OrdinalIgnoreCase))
        {
            return services.AddSignalRWithAzureSignalR(configuration, configureOptions: configureOptions);
        }

        if (string.Equals(provider, "redis", StringComparison.OrdinalIgnoreCase))
        {
            return services.AddSignalRWithRedisBackplane(configuration, configureOptions: configureOptions);
        }

        BuildSignalRBuilder(services, configuration, configureOptions);

        return services;
    }

    /// <summary>
    /// Adds SignalR with Azure SignalR Service for scale-out scenarios.
    /// Enables horizontal scaling across multiple server instances without Redis.
    /// Uses Microsoft.Azure.SignalR package.
    /// </summary>
    public static IServiceCollection AddSignalRWithAzureSignalR(
        this IServiceCollection services,
        IConfiguration configuration,
        string? azureSignalRConnectionString = null,
        Action<Microsoft.AspNetCore.SignalR.HubOptions>? configureOptions = null,
        Action<ServiceOptions>? configureAzureSignalR = null)
    {
        services.TryAddSingleton<IPresenceTracker, PresenceTracker>();

        var connectionString = azureSignalRConnectionString
            ?? configuration.GetConnectionString("AzureSignalR")
            ?? configuration["AzureSignalR:ConnectionString"]
            ?? configuration["SignalR:AzureSignalR:ConnectionString"];

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Azure SignalR connection string is required when SignalR provider is set to Azure. " +
                "Please configure one of: 'ConnectionStrings:AzureSignalR', 'AzureSignalR:ConnectionString', " +
                "or 'SignalR:AzureSignalR:ConnectionString'.");
        }

        var signalRBuilder = BuildSignalRBuilder(services, configuration, configureOptions);
        signalRBuilder.AddAzureSignalR(options =>
        {
            options.ConnectionString = connectionString;
            configureAzureSignalR?.Invoke(options);
        });

        return services;
    }

    /// <summary>
    /// Adds SignalR with Redis backplane for scale-out scenarios.
    /// Enables horizontal scaling across multiple server instances.
    /// Uses Microsoft.AspNetCore.SignalR.StackExchangeRedis package.
    /// </summary>
    public static IServiceCollection AddSignalRWithRedisBackplane(
        this IServiceCollection services,
        IConfiguration configuration,
        string? redisConnectionString = null,
        Action<Microsoft.AspNetCore.SignalR.StackExchangeRedis.RedisOptions>? configureRedis = null,
        Action<Microsoft.AspNetCore.SignalR.HubOptions>? configureOptions = null)
    {
        services.TryAddSingleton<IPresenceTracker, PresenceTracker>();

        // Get Redis connection string
        var connectionString = redisConnectionString 
            ?? configuration.GetConnectionString("Redis")
            ?? configuration["Redis:ConnectionString"]
            ?? configuration["RedisOptions:ConnectionString"];

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Redis connection string is required for SignalR backplane. " +
                "Please provide it via parameter or configure 'ConnectionStrings:Redis' in appsettings.json");
        }

        var signalRBuilder = BuildSignalRBuilder(services, configuration, configureOptions);

        // Add Redis backplane
        signalRBuilder.AddStackExchangeRedis(connectionString, redisOptions =>
        {
            // Configure additional Redis options if provided
            configureRedis?.Invoke(redisOptions);
        });

        return services;
    }

    private static ISignalRServerBuilder BuildSignalRBuilder(
        IServiceCollection services,
        IConfiguration configuration,
        Action<Microsoft.AspNetCore.SignalR.HubOptions>? configureOptions)
    {
        var environment = configuration.GetValue<string>("Environment")?.ToLowerInvariant()
            ?? configuration.GetValue<string>("ASPNETCORE_ENVIRONMENT")?.ToLowerInvariant();
        var isDevelopment = environment == "development" || environment == "dev";

        return services.AddSignalR(options =>
        {
            options.EnableDetailedErrors = isDevelopment;
            options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
            options.HandshakeTimeout = TimeSpan.FromSeconds(15);
            options.KeepAliveInterval = TimeSpan.FromSeconds(15);
            options.MaximumReceiveMessageSize = 1024 * 1024;
            configureOptions?.Invoke(options);
        })
        .AddJsonProtocol(options =>
        {
            options.PayloadSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        });
    }
}
