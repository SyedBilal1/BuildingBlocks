namespace Shared.Foundation.Application.Interfaces.Persistence;

/// <summary>
/// Generic bulk insert abstraction that hides provider specifics while honoring Unit of Work boundaries.
/// </summary>
public interface IBulkInsertService
{
    /// <summary>
    /// Efficiently inserts a collection of new entities using provider-optimized pipelines.
    /// No implicit commit is performed; callers control transactions and SaveChanges via Unit of Work.
    /// </summary>
    /// <typeparam name="T">Entity type mapped in the DbContext.</typeparam>
    /// <param name="entities">Entities to insert. Ignored when empty.</param>
    /// <param name="options">Optional tuning parameters (batch size, timeout, identity handling).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task BulkInsertAsync<T>(
        IEnumerable<T> entities,
        BulkInsertOptions? options = null,
        CancellationToken cancellationToken = default)
        where T : class;
}
