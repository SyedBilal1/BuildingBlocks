namespace Shared.Foundation.Application.Interfaces.Identity;

/// <summary>
/// Interface for user management operations.
/// </summary>
/// <typeparam name="TUser">The user type.</typeparam>
public interface IIdentityService<TUser> where TUser : class
{
    /// <summary>
    /// Creates a new user with the specified password.
    /// </summary>
    Task<(bool Succeeded, string[] Errors)> CreateUserAsync(TUser user, string password);

    /// <summary>
    /// Finds a user by their unique identifier.
    /// </summary>
    Task<TUser?> FindByIdAsync(string userId);

    /// <summary>
    /// Finds a user by their username.
    /// </summary>
    Task<TUser?> FindByNameAsync(string userName);

    /// <summary>
    /// Finds a user by their email address.
    /// </summary>
    Task<TUser?> FindByEmailAsync(string email);

    /// <summary>
    /// Validates the password for the specified user.
    /// </summary>
    Task<bool> CheckPasswordAsync(TUser user, string password);

    /// <summary>
    /// Updates an existing user.
    /// </summary>
    Task<(bool Succeeded, string[] Errors)> UpdateUserAsync(TUser user);

    /// <summary>
    /// Deletes a user.
    /// </summary>
    Task<(bool Succeeded, string[] Errors)> DeleteUserAsync(TUser user);

    /// <summary>
    /// Adds a user to a role.
    /// </summary>
    Task<(bool Succeeded, string[] Errors)> AddToRoleAsync(TUser user, string role);

    /// <summary>
    /// Gets the roles for the specified user.
    /// </summary>
    Task<IList<string>> GetRolesAsync(TUser user);

    /// <summary>
    /// Checks if a user is in the specified role.
    /// </summary>
    Task<bool> IsInRoleAsync(TUser user, string role);
}
