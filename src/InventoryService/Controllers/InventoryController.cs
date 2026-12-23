using CommerceHub.Contracts.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using InventoryService.DTOs;
using InventoryService.Interfaces;

namespace InventoryService.Controllers;

[ApiController]
[Authorize]
[Route("api/inventory")]
[Produces("application/json")]
public sealed class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    /// <summary>
    /// Adds inventory for a product with an initial stock quantity.
    /// </summary>
    [Authorize(Policy = CommerceHubAuthorizationPolicies.AdminOnly)]
    [HttpPost]
    [ProducesResponseType(typeof(InventoryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InventoryDto>> Add(
        [FromBody] AddInventoryRequest request,
        CancellationToken cancellationToken)
    {
        var (created, item, error) = await _inventoryService.AddAsync(request, cancellationToken);
        if (!created)
        {
            return Conflict(new { message = error });
        }

        return CreatedAtAction(nameof(GetByProductId), new { productId = item!.ProductId }, item);
    }

    /// <summary>
    /// Sets the on-hand quantity for a product (must not fall below reserved stock).
    /// </summary>
    [Authorize(Policy = CommerceHubAuthorizationPolicies.AdminOnly)]
    [HttpPut("{productId:guid}")]
    [ProducesResponseType(typeof(InventoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InventoryDto>> Update(
        Guid productId,
        [FromBody] UpdateInventoryRequest request,
        CancellationToken cancellationToken)
    {
        var (found, item, error) = await _inventoryService.UpdateAsync(productId, request, cancellationToken);
        if (!found)
        {
            return NotFound(new { message = $"Inventory not found for product '{productId}'." });
        }

        if (error is not null)
        {
            return Conflict(new { message = error });
        }

        return Ok(item);
    }

    /// <summary>
    /// Reduces available stock by the specified quantity.
    /// </summary>
    [Authorize(Policy = CommerceHubAuthorizationPolicies.InventoryOperator)]
    [HttpPost("{productId:guid}/reduce")]
    [ProducesResponseType(typeof(InventoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InventoryDto>> Reduce(
        Guid productId,
        [FromBody] ReduceInventoryRequest request,
        CancellationToken cancellationToken)
    {
        var (found, item, error) = await _inventoryService.ReduceAsync(productId, request, cancellationToken);
        if (!found)
        {
            return NotFound(new { message = $"Inventory not found for product '{productId}'." });
        }

        if (error is not null)
        {
            return Conflict(new { message = error });
        }

        return Ok(item);
    }

    /// <summary>
    /// Retrieves available stock for a product.
    /// </summary>
    [Authorize(Policy = CommerceHubAuthorizationPolicies.CatalogReader)]
    [HttpGet("{productId:guid}")]
    [ProducesResponseType(typeof(InventoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InventoryDto>> GetByProductId(
        Guid productId,
        CancellationToken cancellationToken)
    {
        var item = await _inventoryService.GetByProductIdAsync(productId, cancellationToken);
        if (item is null)
        {
            return NotFound(new { message = $"Inventory not found for product '{productId}'." });
        }

        return Ok(item);
    }

    /// <summary>
    /// Lists inventory for all products.
    /// </summary>
    [Authorize(Policy = CommerceHubAuthorizationPolicies.CatalogReader)]
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<InventoryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<InventoryDto>>> GetAll(CancellationToken cancellationToken)
    {
        var items = await _inventoryService.GetAllAsync(cancellationToken);
        return Ok(items);
    }

    /// <summary>
    /// Removes the inventory record for a product.
    /// </summary>
    [Authorize(Policy = CommerceHubAuthorizationPolicies.AdminOnly)]
    [HttpDelete("{productId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Remove(Guid productId, CancellationToken cancellationToken)
    {
        var removed = await _inventoryService.RemoveAsync(productId, cancellationToken);
        if (!removed)
        {
            return NotFound(new { message = $"Inventory not found for product '{productId}'." });
        }

        return NoContent();
    }
}