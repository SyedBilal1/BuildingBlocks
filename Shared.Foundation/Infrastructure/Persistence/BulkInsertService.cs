namespace Shared.Foundation.Infrastructure.Persistence;

/// <summary>
/// SQL Server–optimized bulk insert service that participates in the current Unit of Work context/transaction.
/// </summary>
public class BulkInsertService : IBulkInsertService
{
    private const int DefaultBatchSize = 5000;

    private readonly DbContext _context;
    private readonly ILogger<BulkInsertService> _logger;

    public BulkInsertService(DbContext context, ILogger<BulkInsertService> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task BulkInsertAsync<T>(
        IEnumerable<T> entities,
        BulkInsertOptions? options = null,
        CancellationToken cancellationToken = default) where T : class
    {
        ArgumentNullException.ThrowIfNull(entities);

        var items = entities as IList<T> ?? entities.ToList();
        if (items.Count == 0)
        {
            _logger.LogInformation("Bulk insert skipped for {EntityType} because no items were provided.", typeof(T).Name);
            return;
        }

        options ??= new BulkInsertOptions();
        if (options.BatchSize <= 0)
        {
            options.BatchSize = DefaultBatchSize;
        }

        ApplyAuditMetadata(items);

        var entityType = _context.Model.FindEntityType(typeof(T))
            ?? throw new InvalidOperationException($"Entity type {typeof(T).Name} is not part of the DbContext model.");

        var tableName = entityType.GetTableName()
            ?? throw new InvalidOperationException($"Entity {typeof(T).Name} is not mapped to a table.");
        var schema = entityType.GetSchema();
        var storeObject = StoreObjectIdentifier.Table(tableName, schema);

        var properties = entityType.GetProperties()
            .Where(p => !p.IsShadowProperty())
            .Where(p => p.PropertyInfo != null)
            .Where(p => p.GetColumnName(storeObject) != null)
            .Where(p => options.KeepIdentity || p.ValueGenerated != ValueGenerated.OnAdd)
            .ToList();

        if (properties.Count == 0)
        {
            throw new InvalidOperationException($"No mappable properties found for {typeof(T).Name}.");
        }

        var columns = properties
            .Select(property => new ColumnDefinition(
                property.GetColumnName(storeObject)!,
                property.PropertyInfo!,
                Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType))
            .ToList();

        if (_context.Database.GetDbConnection() is not SqlConnection sqlConnection)
        {
            _logger.LogWarning(
                "SqlBulkCopy is not available for provider {Provider}; falling back to AddRangeAsync for {EntityType}.",
                _context.Database.ProviderName,
                typeof(T).Name);

            await _context.Set<T>().AddRangeAsync(items, cancellationToken);
            return;
        }

        var dataTable = BuildDataTable(items, columns);
        await WriteWithSqlBulkCopyAsync(sqlConnection, schema, tableName, columns, options, dataTable, cancellationToken);
    }

    private void ApplyAuditMetadata<T>(IEnumerable<T> entities)
    {
        var now = DateTime.UtcNow;

        foreach (var entity in entities)
        {
            if (entity is IAuditableEntity auditable && auditable.CreatedAt == default)
            {
                auditable.CreatedAt = now;
            }
        }
    }

    private static DataTable BuildDataTable<T>(IEnumerable<T> items, List<ColumnDefinition> columns)
    {
        var table = new DataTable();

        foreach (var column in columns)
        {
            table.Columns.Add(column.ColumnName, column.ColumnType);
        }

        foreach (var item in items)
        {
            var row = table.NewRow();

            foreach (var column in columns)
            {
                var value = column.Property.GetValue(item);
                row[column.ColumnName] = value ?? DBNull.Value;
            }

            table.Rows.Add(row);
        }

        return table;
    }

    private async Task WriteWithSqlBulkCopyAsync(
        SqlConnection connection,
        string? schema,
        string tableName,
        List<ColumnDefinition> columns,
        BulkInsertOptions options,
        DataTable table,
        CancellationToken cancellationToken)
    {
        var shouldClose = connection.State != ConnectionState.Open;
        if (shouldClose)
        {
            await connection.OpenAsync(cancellationToken);
        }

        var transaction = _context.Database.CurrentTransaction?.GetDbTransaction() as SqlTransaction;
        var bulkOptions = options.KeepIdentity ? SqlBulkCopyOptions.KeepIdentity : SqlBulkCopyOptions.Default;

        using var bulkCopy = new SqlBulkCopy(connection, bulkOptions, transaction)
        {
            DestinationTableName = string.IsNullOrWhiteSpace(schema) ? tableName : $"{schema}.{tableName}",
            BatchSize = options.BatchSize
        };

        if (options.TimeoutSeconds.HasValue)
        {
            bulkCopy.BulkCopyTimeout = options.TimeoutSeconds.Value;
        }

        foreach (var column in columns)
        {
            bulkCopy.ColumnMappings.Add(column.ColumnName, column.ColumnName);
        }

        _logger.LogInformation(
            "Starting bulk insert for {EntityType} | Rows: {RowCount} | BatchSize: {BatchSize} | KeepIdentity: {KeepIdentity}",
            tableName,
            table.Rows.Count,
            bulkCopy.BatchSize,
            options.KeepIdentity);

        await bulkCopy.WriteToServerAsync(table, cancellationToken);

        _logger.LogInformation(
            "Completed bulk insert for {EntityType} | Rows: {RowCount}",
            tableName,
            table.Rows.Count);

        if (shouldClose)
        {
            await connection.CloseAsync();
        }
    }

    private sealed record ColumnDefinition(string ColumnName, PropertyInfo Property, Type ColumnType);
}
