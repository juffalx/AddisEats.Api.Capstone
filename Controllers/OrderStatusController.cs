using System.Security.Claims;
using AddisEats.Api.Common;
using AddisEats.Api.DTOs;
using AddisEats.Api.Mappers;
using AddisEats.Api.Models;
using AddisEats.Api.Services.OrderService;
using AddisEats.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[Authorize(Roles = "Restaurant")]
[ApiController]
[Route("api/v1/orders")]
public class OrderStatusController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrderStatusController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(OrderDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public ActionResult<OrderDTO> UpdateStatus(
        int id,
        [FromBody] UpdateOrderStatusRequest request)
    {
        if (!Enum.TryParse<OrderStatus>(request.Status, true, out var status) ||
            !Enum.IsDefined(status))
        {
            return BadRequest(new Error("INVALID_STATUS", "Status is not valid.", 400));
        }

        var found = _orderService.GetById(id);

        if (!found.IsSuccess)
        {
            return StatusCode(found.Error!.Status, found.Error);
        }

        var phone = User.FindFirstValue(ClaimTypes.MobilePhone);

        var ownsRestaurant = Seed.allRestaurant.Any(r =>
            r.Id == found.Value!.RestaurantId && r.OwnerAddress == phone);

        if (!ownsRestaurant)
        {
            return Forbid();
        }

        var result = _orderService.UpdateStatus(id, status);

        return Ok(result.Value!.ToDTOs());
    }
}