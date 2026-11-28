namespace Shared.Foundation.Infrastructure.Identity.Services;

/// <summary>
/// Identity service implementation for user management.
/// Optional and pluggable - only use if Identity is needed.
/// </summary>
/// <typeparam name="TUser">The user entity type.</typeparam>
public class IdentityService<TUser> : IIdentityService<TUser> where TUser : IdentityUser
{
    private readonly UserManager<TUser> _userManager;

    public IdentityService(UserManager<TUser> userManager)
    {
        _userManager = userManager ?? throw new ArgumentNullException(nameof(userManager));
    }

    public async Task<(bool Succeeded, string[] Errors)> CreateUserAsync(TUser user, string password)
    {
        var result = await _userManager.CreateAsync(user, password);
        return (result.Succeeded, result.Errors.Select(e => e.Description).ToArray());
    }

    public async Task<TUser?> FindByIdAsync(string userId)
    {
        return await _userManager.FindByIdAsync(userId);
    }

    public async Task<TUser?> FindByNameAsync(string userName)
    {
        return await _userManager.FindByNameAsync(userName);
    }

    public async Task<TUser?> FindByEmailAsync(string email)
    {
        return await _userManager.FindByEmailAsync(email);
    }

    public async Task<bool> CheckPasswordAsync(TUser user, string password)
    {
        return await _userManager.CheckPasswordAsync(user, password);
    }

    public async Task<(bool Succeeded, string[] Errors)> UpdateUserAsync(TUser user)
    {
        var result = await _userManager.UpdateAsync(user);
        return (result.Succeeded, result.Errors.Select(e => e.Description).ToArray());
    }

    public async Task<(bool Succeeded, string[] Errors)> DeleteUserAsync(TUser user)
    {
        var result = await _userManager.DeleteAsync(user);
        return (result.Succeeded, result.Errors.Select(e => e.Description).ToArray());
    }

    public async Task<(bool Succeeded, string[] Errors)> AddToRoleAsync(TUser user, string role)
    {
        var result = await _userManager.AddToRoleAsync(user, role);
        return (result.Succeeded, result.Errors.Select(e => e.Description).ToArray());
    }

    public async Task<IList<string>> GetRolesAsync(TUser user)
    {
        return await _userManager.GetRolesAsync(user);
    }

    public async Task<bool> IsInRoleAsync(TUser user, string role)
    {
        return await _userManager.IsInRoleAsync(user, role);
    }
}
