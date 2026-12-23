using CommerceHub.Contracts.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductDetailsService.DTOs;
using ProductDetailsService.Interfaces;

namespace ProductDetailsService.Controllers;

[ApiController]
[Authorize]
[Route("api/product-details")]
[Produces("application/json")]
public sealed class ProductDetailsController : ControllerBase
{
    private readonly IProductDetailsService _productDetailsService;

    public ProductDetailsController(IProductDetailsService productDetailsService)
    {
        _productDetailsService = productDetailsService;
    }

    /// <summary>
    /// Creates additional product information for a catalog product.
    /// </summary>
    [Authorize(Policy = CommerceHubAuthorizationPolicies.AdminOnly)]
    [HttpPost]
    [ProducesResponseType(typeof(ProductDetailsDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductDetailsDto>> Create(
        [FromBody] CreateProductDetailsRequest request,
        CancellationToken cancellationToken)
    {
        var (created, detail, error) = await _productDetailsService.CreateAsync(request, cancellationToken);
        if (!created)
        {
            return Conflict(new { message = error });
        }

        return CreatedAtAction(nameof(GetByProductId), new { productId = detail!.ProductId }, detail);
    }

    /// <summary>
    /// Replaces additional product information for the given product.
    /// </summary>
    [Authorize(Policy = CommerceHubAuthorizationPolicies.AdminOnly)]
    [HttpPut("{productId:guid}")]
    [ProducesResponseType(typeof(ProductDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDetailsDto>> Update(
        Guid productId,
        [FromBody] UpdateProductDetailsRequest request,
        CancellationToken cancellationToken)
    {
        var (found, detail) = await _productDetailsService.UpdateAsync(productId, request, cancellationToken);
        if (!found)
        {
            return NotFound(new { message = $"Product details not found for product '{productId}'." });
        }

        return Ok(detail);
    }

    /// <summary>
    /// Retrieves additional product information by product id.
    /// </summary>
    [Authorize(Policy = CommerceHubAuthorizationPolicies.CatalogReader)]
    [HttpGet("{productId:guid}")]
    [ProducesResponseType(typeof(ProductDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDetailsDto>> GetByProductId(
        Guid productId,
        CancellationToken cancellationToken)
    {
        var detail = await _productDetailsService.GetByProductIdAsync(productId, cancellationToken);
        if (detail is null)
        {
            return NotFound(new { message = $"Product details not found for product '{productId}'." });
        }

        return Ok(detail);
    }

    /// <summary>
    /// Lists all product detail records.
    /// </summary>
    [Authorize(Policy = CommerceHubAuthorizationPolicies.CatalogReader)]
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ProductDetailsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProductDetailsDto>>> GetAll(CancellationToken cancellationToken)
    {
        var items = await _productDetailsService.GetAllAsync(cancellationToken);
        return Ok(items);
    }

    /// <summary>
    /// Removes additional product information for the given product.
    /// </summary>
    [Authorize(Policy = CommerceHubAuthorizationPolicies.AdminOnly)]
    [HttpDelete("{productId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid productId, CancellationToken cancellationToken)
    {
        var removed = await _productDetailsService.DeleteAsync(productId, cancellationToken);
        if (!removed)
        {
            return NotFound(new { message = $"Product details not found for product '{productId}'." });
        }

        return NoContent();
    }
}