namespace Shared.Foundation.Infrastructure.SignalR;

/// <summary>
/// Thread-safe implementation of presence tracking for SignalR connections.
/// Uses concurrent dictionaries to handle multiple simultaneous connections.
/// 
/// NOTE: This is an in-memory implementation. For production scenarios with
/// multiple server instances, consider using Redis backplane or a distributed cache.
/// </summary>
public class PresenceTracker : IPresenceTracker
{
    // Stores userId -> { connectionId -> byte } mappings
    // Inner dictionary uses byte as a lightweight value type for set semantics
    private static readonly ConcurrentDictionary<string, ConcurrentDictionary<string, byte>> 
        _onlineUsers = new();

    /// <summary>
    /// Register a new user connection.
    /// Supports multiple connections per user (e.g., multiple browser tabs).
    /// </summary>
    public Task UserConnected(string userId, string connectionId)
    {
        // GetOrAdd ensures thread-safe initialization of user's connection dictionary
        var connections = _onlineUsers.GetOrAdd(
            userId, 
            _ => new ConcurrentDictionary<string, byte>());
        
        // Add the connection ID (byte value is unused, just for set semantics)
        connections.TryAdd(connectionId, 0);
        
        return Task.CompletedTask;
    }

    /// <summary>
    /// Remove a user connection.
    /// If this was the user's last connection, removes the user entirely.
    /// </summary>
    public Task UserDisconnected(string userId, string connectionId)
    {
        if (_onlineUsers.TryGetValue(userId, out var connections))
        {
            // Remove the specific connection
            connections.TryRemove(connectionId, out _);
            
            // If user has no more connections, remove user from online users
            if (connections.IsEmpty)
            {
                _onlineUsers.TryRemove(userId, out _);
            }
        }
        
        return Task.CompletedTask;
    }

    /// <summary>
    /// Get all currently online user IDs in alphabetical order.
    /// </summary>
    public Task<string[]> GetOnlineUsers()
    {
        var onlineUsers = _onlineUsers.Keys
            .OrderBy(k => k)
            .ToArray();
        
        return Task.FromResult(onlineUsers);
    }

    /// <summary>
    /// Get all active connection IDs for a specific user.
    /// Useful for targeted messaging or debugging.
    /// </summary>
    public Task<List<string>> GetConnectionsForUser(string userId)
    {
        if (_onlineUsers.TryGetValue(userId, out var connections))
        {
            return Task.FromResult(connections.Keys.ToList());
        }
        
        return Task.FromResult(new List<string>());
    }
}
