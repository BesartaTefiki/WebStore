using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;
using WebStore.DTOs;
using WebStore.Models;
using WebStore.Services.Interfaces;

namespace WebStore.Controllers
{
    [ApiController]
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _productService;
        private readonly IDistributedCache? _cache;

        private static readonly JsonSerializerOptions CacheJsonOptions =
            new()
            {
                PropertyNameCaseInsensitive = true
            };

        public ProductsController(
            IProductService productService,
            IDistributedCache? cache = null)
        {
            _productService = productService;
            _cache = cache;
        }


        /// <summary>
        /// Returns all products.
        /// </summary>
        /// <remarks>
        /// GET /api/products  
        /// Public endpoint.
        /// </remarks>

        [AllowAnonymous]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProductResourceDto>>> GetProducts()
        {
            const string cacheKey = "all_products";

            if (_cache != null)
            {
                try
                {
                    var cachedJson = await _cache.GetStringAsync(cacheKey);
                    if (!string.IsNullOrEmpty(cachedJson))
                    {
                        var cached =
                            JsonSerializer.Deserialize<IEnumerable<ProductResourceDto>>(
                                cachedJson,
                                CacheJsonOptions);

                        if (cached != null)
                            return Ok(cached);
                    }
                }
                catch
                {
                    await _cache.RemoveAsync(cacheKey);
                }
            }

            var products = await _productService.GetAllAsync();
            var result = products.Select(CreateProductResource).ToList();

            if (_cache != null)
            {
                await _cache.SetStringAsync(
                    cacheKey,
                    JsonSerializer.Serialize(result),
                    new DistributedCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
                    });
            }

            return Ok(result);
        }

        /// <summary>
        /// Returns a product by id.
        /// </summary>
        /// <remarks>
        /// GET /api/products/{id}  
        /// Public endpoint.
        /// </remarks>

        [AllowAnonymous]
        [HttpGet("{id}")]
        public async Task<ActionResult<ProductResourceDto>> GetProduct(int id)
        {
            var product = await _productService.GetByIdAsync(id);
            if (product == null)
                return NotFound();

            return Ok(CreateProductResource(product));
        }

        /// <summary>
        /// Creates a new product.
        /// </summary>
        /// <remarks>
        /// POST /api/products  
        /// Roles allowed: admin, advanced, simple.  
        /// Clients cannot modify products.
        /// </remarks>
        [Authorize(Roles = "admin,advanced,simple")]
        [HttpPost]
        public async Task<ActionResult<ProductResourceDto>> CreateProduct(Product product)
        {
            var created = await _productService.CreateAsync(product);
            return CreatedAtAction(
                nameof(GetProduct),
                new { id = created.Id },
                CreateProductResource(created));
        }

        /// <summary>
        /// Updates an existing product.
        /// </summary>
        /// <remarks>
        /// PUT /api/products/{id}  
        /// Roles allowed: admin, advanced, simple.
        /// </remarks>

        [Authorize(Roles = "admin,advanced,simple")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateProduct(int id, Product product)
        {
            if (id != product.Id)
                return BadRequest();

            await _productService.UpdateAsync(product);
            return NoContent();
        }


        /// <summary>
        /// Deletes a product.
        /// </summary>
        /// <remarks>
        /// DELETE /api/products/{id}  
        /// Roles allowed: admin, advanced, simple.
        /// </remarks>
        [Authorize(Roles = "admin,advanced,simple")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            await _productService.DeleteAsync(id);
            return NoContent();
        }

        /// <summary>
        /// Applies discount to a product.
        /// </summary>
        /// <remarks>
        /// PUT /api/products/{id}/discount  
        /// Only admin can apply discounts.
        /// </remarks>

        [Authorize(Roles = "admin")]
        [HttpPut("{id}/discount")]
        public async Task<IActionResult> SetDiscount(
            int id,
            [FromBody] DiscountRequestDto dto)
        {
            await _productService.ApplyDiscountAsync(id, dto.DiscountPercent);
            return NoContent();
        }

        /// <summary>
        /// Searches products using optional filters.
        /// </summary>
        /// <remarks>
        /// GET /api/products/search  
        /// Public endpoint.
        /// </remarks>
        [AllowAnonymous]
        [HttpGet("search")]
        public async Task<ActionResult<IEnumerable<ProductResourceDto>>> SearchProducts(
            [FromQuery] int? categoryId,
            [FromQuery] int? genderId,
            [FromQuery] int? brandId,
            [FromQuery] decimal? priceMin,
            [FromQuery] decimal? priceMax,
            [FromQuery] int? sizeId,
            [FromQuery] int? colorId,
            [FromQuery] bool? inStock)
        {
            var products = await _productService.SearchAsync(
                categoryId, genderId, brandId,
                priceMin, priceMax, sizeId, colorId, inStock);

            return Ok(products.Select(CreateProductResource));
        }

        /// <summary>
        /// Returns stock quantity for a product.
        /// </summary>
        /// <remarks>
        /// GET /api/products/{id}/quantity  
        /// Public endpoint.
        /// </remarks>
        [AllowAnonymous]
        [HttpGet("{id}/quantity")]
        public async Task<IActionResult> GetProductQuantity(int id)
        {
            var dto = await _productService.GetQuantityAsync(id);
            if (dto == null)
                return NotFound();

            return Ok(dto);
        }

        // ===================== HATEOAS =====================

        private ProductResourceDto CreateProductResource(Product product)
        {
            return new ProductResourceDto
            {
                Product = new ProductDto
                {
                    Id = product.Id,
                    Name = product.Name,
                    Price = product.Price,
                    Quantity = product.Quantity,
                    Category = product.Category?.Name ?? "",
                    Brand = product.Brand?.Name ?? "",
                    Gender = product.Gender?.Name ?? "",
                    Sizes = product.Sizes?.Select(s => s.Name).ToList() ?? new(),
                    Colors = product.Colors?.Select(c => c.Name).ToList() ?? new()
                },
                Links = new()
                {
                    new LinkDto
                    {
                        Rel = "self",
                        Href = Url.Action(nameof(GetProduct), new { id = product.Id })!,
                        Method = "GET"
                    },
                    new LinkDto
                    {
                        Rel = "update",
                        Href = Url.Action(nameof(UpdateProduct), new { id = product.Id })!,
                        Method = "PUT"
                    },
                    new LinkDto
                    {
                        Rel = "delete",
                        Href = Url.Action(nameof(DeleteProduct), new { id = product.Id })!,
                        Method = "DELETE"
                    }
                }
            };
        }
    }
}
