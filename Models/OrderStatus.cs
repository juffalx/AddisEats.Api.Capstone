namespace AddisEats.Api.Models;

public enum OrderStatus
{
    Placed,
    Accepted,
    Preparing,
    OutForDelivery,
    Delivered,
    Cancelled
}