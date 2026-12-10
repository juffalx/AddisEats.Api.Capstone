using AddisEats.Api.Models;

namespace AddisEats.Api.Notifications;

public record OrderStatusChanged(int OrderId, OrderStatus Status);