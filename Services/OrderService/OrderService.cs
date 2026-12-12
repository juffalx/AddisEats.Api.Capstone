
using System.Collections.Generic;
using System.Linq;
using AddisEats.Api.Common;
using AddisEats.Api.DTOs;
using AddisEats.Api.Models;
using AddisEats.Api.Notifications;
using AddisEats.Api.Services.MenuItemService;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Services.OrderService;

public class OrderService : IOrderService
{
    private static readonly List<Order> _order = new();
    private static int _nextId = 0;
    private readonly ILogger<OrderService> _logger;

    private readonly IMenuItemService _menuItemService;

    private readonly IEventBus _events;
    private static readonly object _gate = new();

    public OrderService(
        IMenuItemService menuItemService,
        ILogger<OrderService> logger,
        IEventBus events)
    {
        _menuItemService = menuItemService;
        _logger = logger;
        _events = events;
    }
    public Result<Order> GetById(int id)
    {
        Order? result = _order.FirstOrDefault(r => r.Id == id);

        if (result is null)
        {
            _logger.LogInformation(
    "Order {OrderId} was not found",
    id);
            return Result<Order>.Fail(
                "ORDER_NOT_FOUND",
                "Order was not found.",
                404);
        }

        return Result<Order>.Ok(result);
    }

    public Result<Order> CreateOrder(CreateOrderRequest query, string PhoneNumbers)
    {
        MenuItem? menuItem = _menuItemService.GetById(query.MenuItemId);

        if (menuItem is null)
        {
            return Result<Order>.Fail(
                "MENU_ITEM_NOT_FOUND",
                "Menu item was not found.",
                404);
        }

        decimal totalAmount = menuItem.Price * query.Quantity;

        Order result = new()
        {
            Id = Interlocked.Increment(ref _nextId),
            RestaurantId = query.RestaurantId,
            CustomerName = query.CustomerName,
            DeliveryAddress = query.DeliveryAddress,
            CustomerPhone = PhoneNumbers,
            MenuItemId = query.MenuItemId,
            Quantity = query.Quantity,
            TotalAmount = totalAmount,
            CustomerEmail = query.CustomerEmail,
            PlacedOnUtc = DateTime.UtcNow,
        };

        _order.Add(result);

        _events.Raise(new OrderPlaced(result.Id));

        _logger.LogInformation(
    "Order {OrderId} created with total {TotalAmount}",
    result.Id,
    result.TotalAmount);

        return Result<Order>.Ok(result);
    }

    public Result<Order> UpdateStatus(int id, OrderStatus status)
    {
        Order? order = _order.FirstOrDefault(o => o.Id == id);

        if (order is null)
        {
            return Result<Order>.Fail(
                "ORDER_NOT_FOUND",
                "Order was not found.",
                404);
        }

        order.Status = status;

        _events.Raise(new OrderStatusChanged(order.Id, order.Status));

        _logger.LogInformation(
            "Order {OrderId} status changed to {Status}",
            order.Id,
            order.Status);

        return Result<Order>.Ok(order);
    }
}
