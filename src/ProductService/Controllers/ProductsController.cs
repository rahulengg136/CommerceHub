using CommerceHub.Contracts.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductService.DTOs;
using ProductService.Interfaces;

namespace ProductService.Controllers;

[ApiController]
[Authorize]
[Route("api/products")]
[Produces("application/json")]
public sealed class ProductsController : ControllerBase
{
    private const int MaxPageSize = 100;

    private readonly IProductCatalogService _catalogService;

    public ProductsController(IProductCatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    /// <summary>Admin: create a catalog product.</summary>
    [Authorize(Policy = CommerceHubAuthorizationPolicies.AdminOnly)]
    [HttpPost]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProductResponse>> Create(
        [FromBody] CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        var (created, product) = await _catalogService.CreateAsync(request, cancellationToken);
        if (!created || product is null)
        {
            return Problem("Unable to create product.", statusCode: StatusCodes.Status500InternalServerError);
        }

        return CreatedAtAction(nameof(GetById), new { productId = product.ProductId }, product);
    }

    /// <summary>Admin: remove a catalog product.</summary>
    [Authorize(Policy = CommerceHubAuthorizationPolicies.AdminOnly)]
    [HttpDelete("{productId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid productId, CancellationToken cancellationToken)
    {
        var removed = await _catalogService.DeleteAsync(productId, cancellationToken);
        if (!removed)
        {
            return NotFound(new { message = $"Product '{productId}' was not found." });
        }

        return NoContent();
    }

    /// <summary>Get a product with details and stock from downstream services.</summary>
    [Authorize(Policy = CommerceHubAuthorizationPolicies.CatalogReader)]
    [HttpGet("{productId:guid}")]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductResponse>> GetById(Guid productId, CancellationToken cancellationToken)
    {
        var product = await _catalogService.GetByIdAsync(productId, cancellationToken);
        if (product is null)
        {
            return NotFound(new { message = $"Product '{productId}' was not found." });
        }

        return Ok(product);
    }

    /// <summary>Customer: paginated product list with enriched details and stock.</summary>
    [Authorize(Policy = CommerceHubAuthorizationPolicies.CatalogReader)]
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedProductsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginatedProductsResponse>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        if (page < 1)
        {
            return BadRequest(new { message = "Page must be at least 1." });
        }

        if (pageSize is < 1 or > MaxPageSize)
        {
            return BadRequest(new { message = $"Page size must be between 1 and {MaxPageSize}." });
        }

        var result = await _catalogService.GetPagedAsync(page, pageSize, activeOnly, cancellationToken);
        return Ok(result);
    }
}