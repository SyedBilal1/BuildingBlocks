namespace Shared.Foundation.Application.Interfaces.Security;

/// <summary>
/// Interface for JWT token operations.
/// </summary>
public interface IJwtTokenService
{
    /// <summary>
    /// Generates a JWT token for the specified user with claims.
    /// </summary>
    string GenerateToken(string userId, string userName, IEnumerable<Claim>? additionalClaims = null);

    /// <summary>
    /// Validates a JWT token and returns the claims principal.
    /// </summary>
    ClaimsPrincipal? ValidateToken(string token);

    /// <summary>
    /// Gets the user identifier from a token.
    /// </summary>
    string? GetUserIdFromToken(string token);

    /// <summary>
    /// Checks if a token is expired.
    /// </summary>
    bool IsTokenExpired(string token);
}
