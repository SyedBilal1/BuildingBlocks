namespace Shared.Foundation.Application.Behaviors;

/// <summary>
/// Pipeline behavior that caches query results to improve performance.
/// Only applies to queries (not commands). Uses Redis cache service.
/// </summary>
/// <typeparam name="TRequest">The type of the request (must be a query).</typeparam>
/// <typeparam name="TResponse">The type of the response.</typeparam>
/// <remarks>
/// <para>
/// This behavior automatically caches query results using the ICacheService.
/// Cache keys are generated from the query type name and properties.
/// </para>
/// <para>
/// To enable caching for a query, implement the ICacheableQuery interface
/// and specify the cache key and expiration time.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// // Define a cacheable query:
/// public class GetUserByIdQuery : IQuery&lt;UserDto&gt;, ICacheableQuery
/// {
///     public Guid UserId { get; set; }
///     
///     public string CacheKey => $"user:{UserId}";
///     public TimeSpan? CacheExpiration => TimeSpan.FromMinutes(30);
/// }
/// 
/// // First call: hits database and caches result
/// var user = await _mediator.Send(new GetUserByIdQuery { UserId = userId });
/// 
/// // Subsequent calls: returns cached result (fast!)
/// var cachedUser = await _mediator.Send(new GetUserByIdQuery { UserId = userId });
/// </code>
/// </example>
public class CachingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ICacheService? _cacheService;
    private readonly ILogger<CachingBehavior<TRequest, TResponse>> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CachingBehavior{TRequest, TResponse}"/> class.
    /// </summary>
    /// <param name="cacheService">The cache service (optional).</param>
    /// <param name="logger">The logger instance.</param>
    public CachingBehavior(
        ILogger<CachingBehavior<TRequest, TResponse>> logger,
        ICacheService? cacheService = null)
    {
        _cacheService = cacheService;
        _logger = logger;
    }

    /// <summary>
    /// Handles the request by checking cache first before executing the handler.
    /// </summary>
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        // Only cache queries, not commands
        var isQuery = request is ICacheableQuery;

        if (!isQuery || _cacheService == null)
        {
            return await next();
        }

        var cacheableQuery = (ICacheableQuery)request;
        var cacheKey = cacheableQuery.CacheKey;

        // Try to get from cache
        var cachedResponse = await _cacheService.GetAsync<TResponse>(cacheKey);
        if (cachedResponse != null)
        {
            _logger.LogInformation(
                "Cache hit for {QueryName} with key {CacheKey}",
                typeof(TRequest).Name,
                cacheKey);

            return cachedResponse;
        }

        _logger.LogInformation(
            "Cache miss for {QueryName} with key {CacheKey}",
            typeof(TRequest).Name,
            cacheKey);

        // Execute handler and cache result
        var response = await next();

        if (response != null)
        {
            var expiration = cacheableQuery.CacheExpiration ?? TimeSpan.FromMinutes(10);
            await _cacheService.SetAsync(cacheKey, response, expiration);

            _logger.LogInformation(
                "Cached result for {QueryName} with key {CacheKey} for {Expiration}",
                typeof(TRequest).Name,
                cacheKey,
                expiration);
        }

        return response;
    }
}

/// <summary>
/// Interface for queries that support caching.
/// Implement this interface to enable automatic caching for a query.
/// </summary>
public interface ICacheableQuery
{
    /// <summary>
    /// Gets the cache key for this query.
    /// Should be unique and deterministic based on query parameters.
    /// </summary>
    string CacheKey { get; }

    /// <summary>
    /// Gets the cache expiration time for this query.
    /// If null, uses a default expiration (typically 10 minutes).
    /// </summary>
    TimeSpan? CacheExpiration { get; }
}
