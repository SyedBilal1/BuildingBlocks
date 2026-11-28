namespace Shared.Foundation.Common.Middleware;

/// <summary>
/// Options controlling the behavior of <see cref="GlobalExceptionMiddleware"/>.
/// </summary>
public class GlobalExceptionHandlingOptions
{
    /// <summary>
    /// The default configuration section bound to these options.
    /// </summary>
    public const string DefaultSectionName = "ApiSettings";

    /// <summary>
    /// When <c>true</c>, the real message of unexpected (unmapped) exceptions is returned in the
    /// error response. When <c>false</c>, unexpected exceptions return a generic message so internal
    /// details and stack traces are never leaked. Mapped domain exceptions always return their message
    /// regardless of this flag. Defaults to <c>false</c> for safe-by-default production behavior.
    /// </summary>
    public bool DetailedErrors { get; set; }
}
