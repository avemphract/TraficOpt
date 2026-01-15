using Microsoft.AspNetCore.SignalR;

namespace TraficOpt;

public class TrafficHub : Hub
{
    public async Task SendMessage(string user, string message)
    {
        await Clients.All.SendAsync("ReceiveMessage", user, message);
    }
}
