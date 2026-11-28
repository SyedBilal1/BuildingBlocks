namespace Shared.Foundation.Extensions;

public sealed class SharedFoundationOptions
{
    public bool IncludeLoggingBehavior { get; set; } = true;

    public bool IncludeCachingBehavior { get; set; } = true;

    public bool IncludeValidationBehavior { get; set; } = true;

    public bool IncludeIdempotencyBehavior { get; set; } = true;

    public bool IncludeTransactionBehavior { get; set; } = true;

    public bool RequireAsposeLicense { get; set; }

    public string? AsposeLicensePath { get; set; }
}