using CommerceHub.Contracts.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderService.Checkout;
using OrderService.DTOs;
using OrderService.Interfaces;

namespace OrderService.Controllers;

[ApiController]
[Authorize(Policy = CommerceHubAuthorizationPolicies.CustomerResource)]
[Route("api/orders/{customerId:guid}")]
[Produces("application/json")]
public sealed class OrdersController : ControllerBase
{
    private readonly ICheckoutOrchestrator _checkoutOrchestrator;
    private readonly IOrderQueryService _orderQueryService;

    public OrdersController(ICheckoutOrchestrator checkoutOrchestrator, IOrderQueryService orderQueryService)
    {
        _checkoutOrchestrator = checkoutOrchestrator;
        _orderQueryService = orderQueryService;
    }

    /// <summary>Checkout the customer's cart and create an order (payment not included).</summary>
    [HttpPost("checkout")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<OrderResponse>> Checkout(
        Guid customerId,
        [FromBody] CheckoutRequest? request,
        CancellationToken cancellationToken)
    {
        if (customerId == Guid.Empty)
        {
            return BadRequest(new { message = "customerId must be a non-empty GUID." });
        }

        var result = await _checkoutOrchestrator.CheckoutAsync(customerId, cancellationToken);
        if (!result.Success)
        {
            return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
        }

        return CreatedAtAction(nameof(GetOrder), new { customerId, orderId = result.Order!.OrderId }, result.Order);
    }

    /// <summary>List orders for the customer.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<OrderResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> GetOrders(
        Guid customerId,
        CancellationToken cancellationToken)
    {
        if (customerId == Guid.Empty)
        {
            return BadRequest(new { message = "customerId must be a non-empty GUID." });
        }

        var orders = await _orderQueryService.GetOrdersForCustomerAsync(customerId, cancellationToken);
        return Ok(orders);
    }

    /// <summary>Get a single order belonging to the customer.</summary>
    [HttpGet("{orderId:guid}")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> GetOrder(
        Guid customerId,
        Guid orderId,
        CancellationToken cancellationToken)
    {
        if (customerId == Guid.Empty)
        {
            return BadRequest(new { message = "customerId must be a non-empty GUID." });
        }

        var order = await _orderQueryService.GetOrderAsync(customerId, orderId, cancellationToken);
        if (order is null)
        {
            return NotFound(new { message = $"Order '{orderId}' was not found for this customer." });
        }

        return Ok(order);
    }
}