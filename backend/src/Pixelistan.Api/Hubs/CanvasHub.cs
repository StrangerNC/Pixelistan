using Microsoft.AspNetCore.SignalR;

namespace Pixelistan.Api.Hubs;

public class CanvasHub : Hub
{
    public async Task JoinViewport(int x, int y, int width, int height)
    {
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
