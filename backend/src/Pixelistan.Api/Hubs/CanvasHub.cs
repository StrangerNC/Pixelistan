using Microsoft.AspNetCore.SignalR;

namespace Pixelistan.Api.Hubs;

public class CanvasHub : Hub
{
    public async Task JoinViewport(int x, int y, int width, int height)
    {
        if (width <= 0 || height <= 0 || x < 0 || y < 0)
            throw new HubException("Invalid viewport parameters.");

        var groupName = $"viewport_{x}_{y}_{width}_{height}";
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
    }

    public async Task LeaveViewport(int x, int y, int width, int height)
    {
        var groupName = $"viewport_{x}_{y}_{width}_{height}";
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
    }

    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "global");
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await base.OnDisconnectedAsync(exception);
    }
}
