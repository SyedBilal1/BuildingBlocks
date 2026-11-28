namespace Shared.Foundation.Infrastructure.Persistence;

/// <summary>
/// No-op bulk insert for database-free services to maintain API consistency.
/// </summary>
public class NoOpBulkInsertService : IBulkInsertService
{
    public Task BulkInsertAsync<T>(IEnumerable<T> entities, BulkInsertOptions? options = null, CancellationToken cancellationToken = default) where T : class
    {
        return Task.CompletedTask;
    }
}
