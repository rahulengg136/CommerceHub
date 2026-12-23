using CartService.DTOs;
using CartService.Interfaces;
using CommerceHub.Contracts.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CartService.Controllers;

/// <summary>
/// Cart operations are scoped by the <c>customerId</c> route parameter.
/// </summary>
[ApiController]
[Authorize(Policy = CommerceHubAuthorizationPolicies.CustomerResource)]
[Route("api/cart/{customerId:guid}")]
[Produces("application/json")]
public sealed class CartController : ControllerBase
{
    private readonly ICartService _cartService;

    public CartController(ICartService cartService)
    {
        _cartService = cartService;
    }

    /// <summary>Retrieve the customer's cart with priced line items.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CartResponse>> GetCart(Guid customerId, CancellationToken cancellationToken)
    {
        if (TryInvalidCustomerId(customerId, out var badRequest))
        {
            return badRequest!;
        }

        var cart = await _cartService.GetCartAsync(customerId, cancellationToken);
        return Ok(cart);
    }

    /// <summary>Add a product to the cart (or increase quantity if already present).</summary>
    [HttpPost("items")]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<CartResponse>> AddItem(
        Guid customerId,
        [FromBody] AddCartItemRequest request,
        CancellationToken cancellationToken)
    {
        if (TryInvalidCustomerId(customerId, out var badRequest))
        {
            return badRequest!;
        }

        var (success, cart, error, statusCode) =
            await _cartService.AddItemAsync(customerId, request, cancellationToken);

        if (!success)
        {
            return StatusCode(statusCode, new { message = error });
        }

        return Ok(cart);
    }

    /// <summary>Update quantity for a cart line.</summary>
    [HttpPut("items/{productId:guid}")]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<CartResponse>> UpdateItem(
        Guid customerId,
        Guid productId,
        [FromBody] UpdateCartItemRequest request,
        CancellationToken cancellationToken)
    {
        if (TryInvalidCustomerId(customerId, out var badRequest))
        {
            return badRequest!;
        }

        var (success, cart, error, statusCode) =
            await _cartService.UpdateItemAsync(customerId, productId, request, cancellationToken);

        if (!success)
        {
            return StatusCode(statusCode, new { message = error });
        }

        return Ok(cart);
    }

    /// <summary>Remove a product from the cart.</summary>
    [HttpDelete("items/{productId:guid}")]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CartResponse>> RemoveItem(
        Guid customerId,
        Guid productId,
        CancellationToken cancellationToken)
    {
        if (TryInvalidCustomerId(customerId, out var badRequest))
        {
            return badRequest!;
        }

        var (success, cart, error, statusCode) =
            await _cartService.RemoveItemAsync(customerId, productId, cancellationToken);

        if (!success)
        {
            return StatusCode(statusCode, new { message = error });
        }

        return Ok(cart);
    }

    /// <summary>Remove all items from the customer's cart.</summary>
    [HttpDelete]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CartResponse>> ClearCart(Guid customerId, CancellationToken cancellationToken)
    {
        if (TryInvalidCustomerId(customerId, out var badRequest))
        {
            return badRequest!;
        }

        var cart = await _cartService.ClearCartAsync(customerId, cancellationToken);
        return Ok(cart);
    }

    private bool TryInvalidCustomerId(Guid customerId, out ActionResult? badRequest)
    {
        if (customerId == Guid.Empty)
        {
            badRequest = BadRequest(new { message = "customerId must be a non-empty GUID." });
            return true;
        }

        badRequest = null;
        return false;
    }
}