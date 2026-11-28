namespace Shared.Foundation.Infrastructure.SignalR;

/// <summary>
/// Base SignalR hub for real-time notifications.
/// Implements connection lifecycle, user tracking, and message broadcasting.
/// Extend this class in your microservice to add custom hub methods.
/// </summary>
[Authorize] // Requires authenticated users
public class BaseNotificationHub : Hub
{
    protected readonly ILogger<BaseNotificationHub> _logger;
    protected readonly IPresenceTracker _presenceTracker;

    public BaseNotificationHub(
        ILogger<BaseNotificationHub> logger,
        IPresenceTracker presenceTracker)
    {
        _logger = logger;
        _presenceTracker = presenceTracker;
    }

    /// <summary>
    /// Called when a client connects to the hub.
    /// Tracks user presence and notifies other clients.
    /// </summary>
    public override async Task OnConnectedAsync()
    {
        var userId = GetUserId();
        var connectionId = Context.ConnectionId;
        
        _logger.LogInformation(
            "User {UserId} connected to NotificationHub with connection {ConnectionId}", 
            userId, connectionId);

        // Track user connection
        await _presenceTracker.UserConnected(userId, connectionId);

        // Add user to global Users group
        await Groups.AddToGroupAsync(connectionId, "Users");
        
        // Notify others about user online status
        await Clients.Others.SendAsync("UserOnline", new
        {
            UserId = userId,
            Timestamp = DateTime.UtcNow
        });
        
        // Get list of online users and send to the newly connected user
        var onlineUsers = await _presenceTracker.GetOnlineUsers();
        await Clients.Caller.SendAsync("GetOnlineUsers", onlineUsers);
        
        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Called when a client disconnects from the hub.
    /// Updates presence tracking and notifies other clients.
    /// </summary>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = GetUserId();
        var connectionId = Context.ConnectionId;
        
        _logger.LogInformation(
            "User {UserId} disconnected from NotificationHub. Exception: {Exception}", 
            userId, exception?.Message ?? "None");

        // Remove user connection
        await _presenceTracker.UserDisconnected(userId, connectionId);

        // Remove user from global group
        await Groups.RemoveFromGroupAsync(connectionId, "Users");
        
        // Check if user is still online (may have multiple connections)
        var connections = await _presenceTracker.GetConnectionsForUser(userId);
        if (connections.Count == 0)
        {
            // User is completely offline, notify others
            await Clients.Others.SendAsync("UserOffline", new
            {
                UserId = userId,
                Timestamp = DateTime.UtcNow
            });
        }
        
        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Send a notification to a specific user.
    /// User must be online to receive the notification.
    /// </summary>
    /// <param name="userId">Target user ID</param>
    /// <param name="message">Notification message</param>
    public async Task SendNotificationToUser(string userId, string message)
    {
        var senderId = GetUserId();
        _logger.LogInformation(
            "User {SenderId} sending notification to user {UserId}: {Message}", 
            senderId, userId, message);
        
        await Clients.User(userId).SendAsync("ReceiveNotification", new
        {
            Message = message,
            Timestamp = DateTime.UtcNow,
            SenderId = senderId,
            Type = "Direct"
        });
    }

    /// <summary>
    /// Broadcast a notification to all connected users.
    /// </summary>
    /// <param name="message">Broadcast message</param>
    public async Task SendNotificationToAll(string message)
    {
        var senderId = GetUserId();
        _logger.LogInformation(
            "User {SenderId} broadcasting notification to all users: {Message}", 
            senderId, message);
        
        await Clients.All.SendAsync("ReceiveNotification", new
        {
            Message = message,
            Timestamp = DateTime.UtcNow,
            SenderId = senderId,
            Type = "Broadcast"
        });
    }

    /// <summary>
    /// Join a specific group for targeted notifications.
    /// Groups can represent projects, teams, or any logical grouping.
    /// </summary>
    /// <param name="groupName">Name of the group to join</param>
    public async Task JoinGroup(string groupName)
    {
        var userId = GetUserId();
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
        
        _logger.LogInformation(
            "User {UserId} joined group {GroupName}", 
            userId, groupName);
        
        await Clients.Group(groupName).SendAsync("UserJoinedGroup", new
        {
            UserId = userId,
            GroupName = groupName,
            Timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Leave a specific group.
    /// </summary>
    /// <param name="groupName">Name of the group to leave</param>
    public async Task LeaveGroup(string groupName)
    {
        var userId = GetUserId();
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
        
        _logger.LogInformation(
            "User {UserId} left group {GroupName}", 
            userId, groupName);
        
        await Clients.Group(groupName).SendAsync("UserLeftGroup", new
        {
            UserId = userId,
            GroupName = groupName,
            Timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Send a notification to a specific group.
    /// </summary>
    /// <param name="groupName">Target group name</param>
    /// <param name="message">Notification message</param>
    public async Task SendNotificationToGroup(string groupName, string message)
    {
        var senderId = GetUserId();
        _logger.LogInformation(
            "User {SenderId} sending notification to group {GroupName}: {Message}", 
            senderId, groupName, message);
        
        await Clients.Group(groupName).SendAsync("ReceiveNotification", new
        {
            Message = message,
            Timestamp = DateTime.UtcNow,
            SenderId = senderId,
            GroupName = groupName,
            Type = "Group"
        });
    }

    /// <summary>
    /// Get the current user's ID from the JWT token claims.
    /// Extracts the NameIdentifier claim which contains the Okta user ID.
    /// </summary>
    protected virtual string GetUserId()
    {
        // Extract user ID from JWT token claims
        // Okta typically uses 'sub' claim or NameIdentifier
        var userId = Context.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                  ?? Context.User?.FindFirst("sub")?.Value
                  ?? Context.User?.FindFirst("uid")?.Value;
        
        if (string.IsNullOrEmpty(userId))
        {
            _logger.LogWarning(
                "Unable to extract user ID from claims for connection {ConnectionId}", 
                Context.ConnectionId);
            return Context.ConnectionId; // Fallback to connection ID
        }
        
        return userId;
    }
}
