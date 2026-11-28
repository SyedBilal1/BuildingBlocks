namespace Shared.Foundation.Extensions;

/// <summary>
/// Extension methods for registering script execution abstractions.
/// </summary>
public static class ScriptingServiceExtensions
{
    /// <summary>
    /// Registers shared scripting abstractions without registering a runtime-specific executor.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddScriptingAbstractions(this IServiceCollection services)
    {
        services.TryAddSingleton<IScriptCatalog, InMemoryScriptCatalog>();

        return services;
    }

    /// <summary>
    /// Registers the no-operation script executor for tests, placeholder services, or no-execution scenarios.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddNoOpScriptExecutor(this IServiceCollection services)
    {
        services.AddScriptingAbstractions();
        services.AddScoped<IScriptExecutor, NoOpScriptExecutor>();

        return services;
    }

    /// <summary>
    /// Registers an empty in-memory script catalog.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddInMemoryScriptCatalog(this IServiceCollection services)
    {
        services.RemoveAll<IScriptCatalog>();
        services.AddSingleton<IScriptCatalog, InMemoryScriptCatalog>();

        return services;
    }

    /// <summary>
    /// Registers an in-memory script catalog from known script definitions.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="scripts">The scripts to register.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddInMemoryScriptCatalog(
        this IServiceCollection services,
        IEnumerable<ScriptDefinition> scripts)
    {
        ArgumentNullException.ThrowIfNull(scripts);

        services.RemoveAll<IScriptCatalog>();
        services.AddSingleton<IScriptCatalog>(new InMemoryScriptCatalog(scripts));

        return services;
    }

    /// <summary>
    /// Registers an in-memory script catalog using code-based configuration.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Action used to register scripts.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddInMemoryScriptCatalog(
        this IServiceCollection services,
        Action<InMemoryScriptCatalog> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        var catalog = new InMemoryScriptCatalog();
        configure(catalog);

        services.RemoveAll<IScriptCatalog>();
        services.AddSingleton<IScriptCatalog>(catalog);

        return services;
    }

    /// <summary>
    /// Registers an in-memory script catalog from a configuration section containing script definitions.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration section or root containing script definitions.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddInMemoryScriptCatalog(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var scripts = configuration.Get<List<ScriptDefinition>>() ?? new List<ScriptDefinition>();

        return services.AddInMemoryScriptCatalog(scripts);
    }
}