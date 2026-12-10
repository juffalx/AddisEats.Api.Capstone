using AddisEats.Api.Authorization;
using AddisEats.Api.Services.OrderService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AddisEats.Api.Hubs;

[Authorize]
public class OrderHub : Hub
{
    private readonly IOrderService _orders;
    private readonly IAuthorizationService _authorization;
    private readonly ILogger<OrderHub> _logger;

    public OrderHub(
        IOrderService orders,
        IAuthorizationService authorization,
        ILogger<OrderHub> logger)
    {
        _orders = orders;
        _authorization = authorization;
        _logger = logger;
    }

    public async Task Watch(int orderId)
    {
        var found = _orders.GetById(orderId);

        if (!found.IsSuccess)
        {
            throw new HubException("Not permitted.");
        }

        var result = await _authorization.AuthorizeAsync(
            Context.User!,
            found.Value!,
            OrderOperations.Read);

        if (!result.Succeeded)
        {
            _logger.LogWarning(
                "Watch refused for order {OrderId} on {ConnectionId}",
                orderId,
                Context.ConnectionId);

            throw new HubException("Not permitted.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, HubNames.OrderGroup(orderId));
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Hub connected {ConnectionId}", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("Hub disconnected {ConnectionId}", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}