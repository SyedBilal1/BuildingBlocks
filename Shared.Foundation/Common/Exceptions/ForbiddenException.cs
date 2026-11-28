namespace Shared.Foundation.Common.Exceptions;

/// <summary>
/// Exception thrown when an authenticated user is not permitted to perform an action.
/// </summary>
public class ForbiddenException : Exception
{
    public ForbiddenException(string message)
        : base(message)
    {
    }

    public ForbiddenException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
