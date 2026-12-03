
using System.Security.Claims;
using AddisEats.Api.Authorization;
using AddisEats.Api.Common;
using AddisEats.Api.DTOs;
using AddisEats.Api.Mappers;
using AddisEats.Api.Services.OrderService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[Authorize(Roles = "Customer")]
[ApiController]
[Route("api/v1/orders")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly IAuthorizationService _authorizationService;

    public OrdersController(
    IOrderService orderService,
    IAuthorizationService authorizationService)
    {
        _orderService = orderService;
        _authorizationService = authorizationService;
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDTO>> GetById(int id)
    {
        var result = _orderService.GetById(id);

        if (!result.IsSuccess)
        {
            return StatusCode(result.Error!.Status, result.Error);
        }

        var authorizationResult = await _authorizationService.AuthorizeAsync(
            User,
            result.Value!,
            OrderOperations.Read);

        if (!authorizationResult.Succeeded)
        {
            return Forbid();
        }

        return Ok(result.Value!.ToDTOs());
    }

    [HttpPost]
    [ProducesResponseType(typeof(OrderDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public ActionResult<OrderDTO> CreateOrder(
        [FromBody] CreateOrderRequest request)
    {

        var customerPhone = User.FindFirstValue(ClaimTypes.MobilePhone);

        if (customerPhone is null)
        {
            return Unauthorized();
        }

        var result = _orderService.CreateOrder(request, customerPhone);

        if (!result.IsSuccess)
        {
            return StatusCode(result.Error!.Status, result.Error);
        }

        var order = result.Value!;

        return CreatedAtAction(
            nameof(GetById),
            new { id = order.Id },
            order.ToDTOs()
        );
    }
}
