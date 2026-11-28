namespace Shared.Foundation.Infrastructure.Caching.Options;

/// <summary>
/// Redis cache configuration options.
/// </summary>
public class RedisOptions
{
    /// <summary>
    /// Gets or sets the Redis connection string.
    /// Format: "host:port,password=xxx,ssl=true,abortConnect=false"
    /// </summary>
    public string ConnectionString { get; set; } = "localhost:6379";

    /// <summary>
    /// Gets or sets the Redis database number (0-15 for default Redis).
    /// Use different databases for project isolation.
    /// </summary>
    public int Database { get; set; } = 0;

    /// <summary>
    /// Gets or sets the project name for cache key namespacing.
    /// </summary>
    public string ProjectName { get; set; } = "DefaultProject";

    /// <summary>
    /// Gets or sets the environment name for cache key namespacing.
    /// </summary>
    public string Environment { get; set; } = "Development";

    /// <summary>
    /// Gets or sets the default cache expiration time in minutes.
    /// </summary>
    public int DefaultExpirationMinutes { get; set; } = 60;

    /// <summary>
    /// Gets or sets the key prefix delimiter.
    /// </summary>
    public string KeyDelimiter { get; set; } = ":";

    /// <summary>
    /// Gets or sets whether to enable connection pooling.
    /// </summary>
    public bool EnableConnectionPooling { get; set; } = true;

    /// <summary>
    /// Gets or sets the connection timeout in milliseconds.
    /// </summary>
    public int ConnectTimeout { get; set; } = 5000;

    /// <summary>
    /// Gets or sets the sync timeout in milliseconds.
    /// </summary>
    public int SyncTimeout { get; set; } = 5000;

    /// <summary>
    /// Gets or sets whether to abort connection on connect failure.
    /// Set to false for better fault tolerance.
    /// </summary>
    public bool AbortOnConnectFail { get; set; } = false;

    /// <summary>
    /// Gets or sets the number of connection retry attempts.
    /// </summary>
    public int ConnectRetry { get; set; } = 3;

    /// <summary>
    /// Gets or sets whether to use SSL/TLS.
    /// </summary>
    public bool UseSsl { get; set; } = false;

    /// <summary>
    /// Gets or sets whether to allow admin operations (FLUSHDB, KEYS, etc.).
    /// Disable in production for security.
    /// </summary>
    public bool AllowAdmin { get; set; } = false;

    /// <summary>
    /// Gets or sets the instance name for Redis data protection.
    /// </summary>
    public string? InstanceName { get; set; }

    /// <summary>
    /// Gets the default expiration as TimeSpan.
    /// </summary>
    public TimeSpan DefaultExpiration => TimeSpan.FromMinutes(DefaultExpirationMinutes);
}
