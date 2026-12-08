using AddisEats.Api.Services.OrderService;

namespace AddisEats.Api.Notifications;

public class OrderPlacedEmailHandler : IEventHandler<OrderPlaced>
{
    private readonly IOrderService _orders;
    private readonly ITemplateRenderer _templates;
    private readonly IEmailSender _email;
    private readonly ILogger<OrderPlacedEmailHandler> _logger;

    public OrderPlacedEmailHandler(
        IOrderService orders,
        ITemplateRenderer templates,
        IEmailSender email,
        ILogger<OrderPlacedEmailHandler> logger)
    {
        _orders = orders;
        _templates = templates;
        _email = email;
        _logger = logger;
    }

    public async Task HandleAsync(OrderPlaced e, CancellationToken ct)
    {
        var found = _orders.GetById(e.OrderId);

        if (!found.IsSuccess || string.IsNullOrWhiteSpace(found.Value!.CustomerEmail))
        {
            return;
        }

        var order = found.Value!;

        var values = new Dictionary<string, string>
        {
            ["CustomerName"] = order.CustomerName,
            ["OrderRef"] = Formatting.Reference(order.Id, order.PlacedOnUtc),
            ["TotalEtb"] = Formatting.Etb(order.TotalAmount),
            ["PlacedAt"] = Formatting.LocalTime(order.PlacedOnUtc)
        };

        var message = new EmailMessage(
            order.CustomerEmail,
            "Your Addis Eats order is confirmed",
            _templates.RenderHtml("order-confirmed", "en", values),
            _templates.RenderText("order-confirmed", "en", values));

        var result = await _email.SendAsync(message, ct);

        if (result.IsSuccess)
        {
            _logger.LogInformation("Confirmation sent for order {OrderId}", order.Id);
        }
        else
        {
            _logger.LogWarning(
                "Confirmation failed for order {OrderId} with {ErrorCode}",
                order.Id,
                result.Error!.Code);
        }
    }
}