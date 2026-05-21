using Microsoft.AspNetCore.SignalR;

namespace Pixelistan.Api.Hubs;

public class CanvasHub : Hub
{
    public async Task JoinViewport(int x, int y, int width, int height)
    {
        var groupName = $"viewport_{x}_{y}_{width}_{height}";
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
        await Groups.AddToGroupAsync(Context.ConnectionId, "global");
    }

    public async Task LeaveViewport()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, "global");
    }

    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "global");
        await base.OnConnectedAsync();
    }
}
