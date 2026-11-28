namespace Shared.Foundation.Extensions;

/// <summary>
/// Extension methods for registering persistence services.
/// </summary>
public static class PersistenceServiceExtensions
{
    /// <summary>
    /// Registers the Unit of Work and repository infrastructure.
    /// </summary>
    /// <typeparam name="TContext">The DbContext type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration.</param>
    /// <param name="connectionStringName">The connection string name (default: "DefaultConnection").</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddPersistence<TContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        string connectionStringName = "DefaultConnection")
        where TContext : DbContext
    {
        // Register DbContext
        var connectionString = configuration.GetConnectionString(connectionStringName);
        
        services.AddDbContext<TContext>(options =>
            options.UseSharedFoundationSqlServer(configuration, connectionStringName));

        // Register DbContext as the base type for UnitOfWork
        services.AddScoped<DbContext>(provider => provider.GetRequiredService<TContext>());

        // Register bulk insert
        services.AddScoped<IBulkInsertService, BulkInsertService>();

        // Register Unit of Work
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IUnitOfWorkFactory, UnitOfWorkFactory>();

        return services;
    }

    /// <summary>
    /// Registers the Unit of Work without DbContext registration.
    /// Use this when DbContext is already registered.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddUnitOfWork(this IServiceCollection services)
    {
        services.AddScoped<IBulkInsertService, BulkInsertService>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IUnitOfWorkFactory, UnitOfWorkFactory>();
        return services;
    }

    /// <summary>
    /// Registers a no-operation Unit of Work for microservices that don't use a database.
    /// Provides architectural consistency for CQRS, MediatR pipelines, and Clean Architecture
    /// without requiring DbContext or database dependencies.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection.</returns>
    /// <remarks>
    /// Use cases:
    /// - Azure Data Lake integrations
    /// - Fabric Pipeline APIs
    /// - External API aggregations
    /// - Message-only microservices
    /// - File processing services
    /// - Any non-database microservice requiring IUnitOfWork for architectural alignment
    /// 
    /// Note: SaveChangesAsync() returns 0, transactions are no-ops, Repository() throws InvalidOperationException.
    /// This is intentional to maintain interface compatibility while preventing misuse.
    /// </remarks>
    /// <example>
    /// <code>
    /// // In Program.cs for a non-database microservice
    /// builder.Services.AddNoOpUnitOfWork();
    /// 
    /// // In your handlers/services
    /// public class ProcessDataHandler
    /// {
    ///     private readonly IUnitOfWork _unitOfWork;
    ///     
    ///     public ProcessDataHandler(IUnitOfWork unitOfWork)
    ///     {
    ///         _unitOfWork = unitOfWork; // Works with CQRS/MediatR patterns
    ///     }
    ///     
    ///     public async Task Handle()
    ///     {
    ///         // Your business logic with external APIs, Data Lake, etc.
    ///         
    ///         // No-op, safe to call
    ///         await _unitOfWork.SaveChangesAsync();
    ///     }
    /// }
    /// </code>
    /// </example>
    public static IServiceCollection AddNoOpUnitOfWork(this IServiceCollection services)
    {
        services.AddScoped<IBulkInsertService, NoOpBulkInsertService>();
        services.AddScoped<IUnitOfWork, NoOpUnitOfWork>();
        services.AddSingleton<IUnitOfWorkFactory, UnitOfWorkFactory>();
        return services;
    }
}
