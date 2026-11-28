namespace Shared.Foundation.Application.Interfaces.Persistence;

/// <summary>
/// Options controlling bulk insert behavior.
/// </summary>
public class BulkInsertOptions
{
    /// <summary>
    /// Number of rows per batch sent to the database. Defaults to 5,000.
    /// </summary>
    public int BatchSize { get; set; } = 5000;

    /// <summary>
    /// Command timeout in seconds. Null uses the provider default.
    /// </summary>
    public int? TimeoutSeconds { get; set; }

    /// <summary>
    /// When true, identity/ValueGenerated.OnAdd columns are included in the payload.
    /// </summary>
    public bool KeepIdentity { get; set; }
}
