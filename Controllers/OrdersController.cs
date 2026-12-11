
using System.Security.Claims;
using AddisEats.Api.Authorization;
using AddisEats.Api.Common;
using AddisEats.Api.DTOs;
using AddisEats.Api.Mappers;
using AddisEats.Api.Services.ComplaintService;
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
    private readonly IComplaintService _complaintService;

    public OrdersController(
        IOrderService orderService,
        IAuthorizationService authorizationService,
        IComplaintService complaintService)
    {
        _orderService = orderService;
        _authorizationService = authorizationService;
        _complaintService = complaintService;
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

    [HttpPost("{id:int}/complaints")]
    [ProducesResponseType(typeof(ComplaintDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ComplaintDTO>> CreateComplaint(
    int id, [FromBody] CreateComplaintRequest request)
    {
        var order = _orderService.GetById(id);
        if (!order.IsSuccess)
            return StatusCode(order.Error!.Status, order.Error);

        // Authorized against the order (Day 62): only its owner may complain about it.
        var authorization = await _authorizationService.AuthorizeAsync(
            User, order.Value!, OrderOperations.Read);
        if (!authorization.Succeeded)
            return Forbid();

        var result = _complaintService.Add(id, request.Text.Trim());
        if (!result.IsSuccess)
            return StatusCode(result.Error!.Status, result.Error);

        return CreatedAtAction(
            nameof(GetComplaint),
            new { id, complaintId = result.Value!.Id },
            result.Value.ToDTO());
    }

    [HttpGet("{id:int}/complaints/{complaintId:int}")]
    [ProducesResponseType(typeof(ComplaintDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ComplaintDTO>> GetComplaint(int id, int complaintId)
    {
        var order = _orderService.GetById(id);
        if (!order.IsSuccess)
            return StatusCode(order.Error!.Status, order.Error);

        var authorization = await _authorizationService.AuthorizeAsync(
            User, order.Value!, OrderOperations.Read);
        if (!authorization.Succeeded)
            return Forbid();

        var complaint = _complaintService.GetById(complaintId);

        // A complaint that belongs to another order is "not found", never leaked.
        if (!complaint.IsSuccess || complaint.Value!.OrderId != id)
            return NotFound(new Error("COMPLAINT_NOT_FOUND", "Complaint was not found.", 404));

        return Ok(complaint.Value.ToDTO());
    }
}
