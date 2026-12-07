using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace MediCare.Web.Hubs;

/// <summary>
/// SignalR hub for real-time notifications. Each signed-in user joins their
/// own group ("user-{userId}") so controllers can push to one user only.
/// </summary>
[Authorize]
public class NotificationsHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier;
        if (!string.IsNullOrEmpty(userId))
            await Groups.AddToGroupAsync(Context.ConnectionId, "user-" + userId);
        await base.OnConnectedAsync();
    }

    /// <summary>Helper used by controllers: push a toast to one user.</summary>
    public static string GroupFor(string userId) => "user-" + userId;
}
