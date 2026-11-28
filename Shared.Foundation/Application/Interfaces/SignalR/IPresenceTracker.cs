namespace Shared.Foundation.Application.Interfaces.SignalR;

/// <summary>
/// Service interface for tracking online users and their SignalR connections.
/// </summary>
public interface IPresenceTracker
{
    /// <summary>
    /// Register a new user connection.
    /// </summary>
    Task UserConnected(string userId, string connectionId);
    
    /// <summary>
    /// Remove a user connection.
    /// </summary>
    Task UserDisconnected(string userId, string connectionId);
    
    /// <summary>
    /// Get all currently online user IDs.
    /// </summary>
    Task<string[]> GetOnlineUsers();
    
    /// <summary>
    /// Get all connection IDs for a specific user.
    /// </summary>
    Task<List<string>> GetConnectionsForUser(string userId);
}
