namespace Shared.Foundation.Extensions;

/// <summary>
/// Extension methods for registering Redis caching services.
/// </summary>
public static class RedisCacheServiceExtensions
{
    /// <summary>
    /// Registers Redis caching services with project isolation.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Configuration section containing Redis options.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddRedisCache(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        return services.AddRedisCache(configuration, null);
    }

    /// <summary>
    /// Registers Redis caching services with project isolation and custom configuration.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Configuration section containing Redis options.</param>
    /// <param name="configureOptions">Optional action to configure Redis options.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddRedisCache(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<RedisOptions>? configureOptions)
    {
        // Bind and configure Redis options
        var redisOptions = new RedisOptions();
        configuration.Bind(redisOptions);
        configureOptions?.Invoke(redisOptions);

        services.Configure<RedisOptions>(options =>
        {
            configuration.Bind(options);
            configureOptions?.Invoke(options);
        });

        // Register ConnectionMultiplexer as singleton
        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var logger = sp.GetRequiredService<ILogger<IConnectionMultiplexer>>();
            var configOptions = ConfigurationOptions.Parse(redisOptions.ConnectionString);
            configOptions.ConnectTimeout = redisOptions.ConnectTimeout;
            configOptions.SyncTimeout = redisOptions.SyncTimeout;
            configOptions.AbortOnConnectFail = redisOptions.AbortOnConnectFail;
            configOptions.ConnectRetry = redisOptions.ConnectRetry;
            configOptions.Ssl = redisOptions.UseSsl;
            configOptions.AllowAdmin = redisOptions.AllowAdmin;

            var multiplexer = ConnectionMultiplexer.Connect(configOptions);
            
            // Log connection events
            multiplexer.ConnectionFailed += (sender, args) =>
            {
                logger.LogError("Redis connection failed: {EndPoint} - {FailureType}", 
                    args.EndPoint, args.FailureType);
            };

            multiplexer.ConnectionRestored += (sender, args) =>
            {
                logger.LogInformation("Redis connection restored: {EndPoint}", args.EndPoint);
            };

            multiplexer.ErrorMessage += (sender, args) =>
            {
                logger.LogError("Redis error: {Message}", args.Message);
            };

            logger.LogInformation("Redis connection established successfully. Database: {Database}, Project: {Project}, Environment: {Environment}",
                redisOptions.Database, redisOptions.ProjectName, redisOptions.Environment);

            return multiplexer;
        });

        // Register cache key builder
        services.AddSingleton<ICacheKeyBuilder, CacheKeyBuilder>();

        // Register cache service
        services.AddScoped<ICacheService, RedisCacheService>();
        services.Replace(ServiceDescriptor.Singleton<IIdempotencyStore, RedisIdempotencyStore>());

        return services;
    }

    /// <summary>
    /// Registers Redis caching services with inline configuration.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="connectionString">Redis connection string.</param>
    /// <param name="projectName">Project name for cache isolation.</param>
    /// <param name="environment">Environment name for cache isolation.</param>
    /// <param name="database">Redis database number (default: 0).</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddRedisCache(
        this IServiceCollection services,
        string connectionString,
        string projectName,
        string environment,
        int database = 0)
    {
        services.Configure<RedisOptions>(options =>
        {
            options.ConnectionString = connectionString;
            options.ProjectName = projectName;
            options.Environment = environment;
            options.Database = database;
        });

        // Register ConnectionMultiplexer as singleton
        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var logger = sp.GetRequiredService<ILogger<IConnectionMultiplexer>>();
            
            var configOptions = ConfigurationOptions.Parse(connectionString);
            configOptions.AbortOnConnectFail = false;
            configOptions.ConnectRetry = 3;

            var multiplexer = ConnectionMultiplexer.Connect(configOptions);
            
            logger.LogInformation("Redis connection established. Database: {Database}, Project: {Project}, Environment: {Environment}",
                database, projectName, environment);

            return multiplexer;
        });

        // Register cache key builder
        services.AddSingleton<ICacheKeyBuilder, CacheKeyBuilder>();

        // Register cache service
        services.AddScoped<ICacheService, RedisCacheService>();
        services.Replace(ServiceDescriptor.Singleton<IIdempotencyStore, RedisIdempotencyStore>());

        return services;
    }

    /// <summary>
    /// Registers multiple Redis cache services for different projects/environments.
    /// Each registration gets its own namespace isolation.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configurations">Dictionary of named configurations.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddMultipleRedisCaches(
        this IServiceCollection services,
        IDictionary<string, Action<RedisOptions>> configurations)
    {
        foreach (var config in configurations)
        {
            var options = new RedisOptions();
            config.Value(options);

            // Register named options
            services.Configure<RedisOptions>(config.Key, opts => config.Value(opts));
        }

        // Default registration uses the first configuration
        var firstConfig = configurations.First();
        var defaultOptions = new RedisOptions();
        firstConfig.Value(defaultOptions);

        services.Configure<RedisOptions>(opts => firstConfig.Value(opts));
        
        return services.AddRedisCache(
            defaultOptions.ConnectionString,
            defaultOptions.ProjectName,
            defaultOptions.Environment,
            defaultOptions.Database);
    }
}
