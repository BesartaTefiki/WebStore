using WebStore.DTOs;
using WebStore.Models;
using WebStore.Repositories.Interfaces;
using WebStore.Services.Interfaces;
using WebStore.Search.Services;
using WebStore.Search.Models;
using WebStore.Exceptions;

namespace WebStore.Services
{
    public class ProductService : IProductService
    {
        private readonly IProductRepository _productRepository;
        private readonly IOrderRepository _orderRepository;
        private readonly IProductSearchService _productSearchService;

        public ProductService(
            IProductRepository productRepository,
            IOrderRepository orderRepository,
            IProductSearchService productSearchService)
        {
            _productRepository = productRepository;
            _orderRepository = orderRepository;
            _productSearchService = productSearchService;
        }

        public async Task<IEnumerable<Product>> GetAllAsync()
        {
            try
            {
                var products = await _productRepository.GetAllProducts();
                return products ?? Enumerable.Empty<Product>();
            }
            catch (RepositoryException ex)
            {
                throw new ServiceException("Failed to retrieve products", ex);
            }
        }


        public async Task<Product?> GetByIdAsync(int id)
        {
            try
            {
                return await _productRepository.GetProductById(id);
            }
            catch (RepositoryException ex)
            {
                throw new ServiceException($"Failed to retrieve product {id}", ex);
            }
        }

        public async Task<Product> CreateAsync(Product product)
        {
            try
            {
                await _productRepository.AddProduct(product);

                await _productSearchService.IndexAsync(MapToSolrDocument(product));

                return product;
            }
            catch (RepositoryException ex)
            {
                throw new ServiceException("Failed to create product", ex);
            }
        }

        public async Task UpdateAsync(Product product)
        {
            try
            {
                await _productRepository.UpdateProduct(product);

                await _productSearchService.IndexAsync(MapToSolrDocument(product));
            }
            catch (RepositoryException ex)
            {
                throw new ServiceException($"Failed to update product {product.Id}", ex);
            }
        }

        public async Task DeleteAsync(int id)
        {
            try
            {
                await _productRepository.DeleteProduct(id);
                await _productSearchService.DeleteAsync(id);
            }
            catch (RepositoryException ex)
            {
                throw new ServiceException($"Failed to delete product {id}", ex);
            }
        }

        public async Task<IEnumerable<Product>> SearchAsync(
            int? categoryId,
            int? genderId,
            int? brandId,
            decimal? priceMin,
            decimal? priceMax,
            int? sizeId,
            int? colorId,
            bool? inStock)
        {
            try
            {
                return await _productRepository.SearchAsync(
                    categoryId, genderId, brandId,
                    priceMin, priceMax, sizeId, colorId, inStock);
            }
            catch (RepositoryException ex)
            {
                throw new ServiceException("Product search failed", ex);
            }
        }

        public async Task<ProductQuantityDto?> GetQuantityAsync(int productId)
        {
            try
            {
                var product = await _productRepository.GetProductById(productId);
                if (product == null) return null;

                var orders = await _orderRepository.GetAllWithDetailsAsync();

                var soldQuantity = orders
                    .Where(o => o.Status == "Confirmed")
                    .SelectMany(o => o.Items)
                    .Where(oi => oi.ProductId == productId)
                    .Sum(oi => oi.Quantity);

                return new ProductQuantityDto
                {
                    ProductId = product.Id,
                    Name = product.Name,
                    InitialQuantity = product.Quantity,
                    SoldQuantity = soldQuantity,
                    CurrentQuantity = product.Quantity - soldQuantity
                };
            }
            catch (RepositoryException ex)
            {
                throw new ServiceException(
                    $"Failed to retrieve quantity for product {productId}", ex);
            }
        }

        public async Task ApplyDiscountAsync(int productId, decimal discountPercent)
        {
            if (discountPercent < 0 || discountPercent > 100)
                throw new ServiceException("Discount must be between 0 and 100.");

            var product = await _productRepository.GetProductById(productId);
            if (product == null)
                throw new ServiceException($"Product {productId} does not exist.");

            product.DiscountPercent = discountPercent;
            await UpdateAsync(product);
        }

        public async Task RemoveDiscountAsync(int productId)
        {
            var product = await _productRepository.GetProductById(productId);
            if (product == null)
                throw new ServiceException($"Product {productId} does not exist.");

            product.DiscountPercent = 0;
            await UpdateAsync(product);
        }

        private static ProductSolrDocument MapToSolrDocument(Product product)
        {
            return new ProductSolrDocument
            {
                Id = product.Id,
                Name = new List<string> { product.Name },
                Description = product.Description == null
                    ? null
                    : new List<string> { product.Description },
                Price = product.Price,
                Quantity = new List<int> { product.Quantity },
                CategoryId = new List<int> { product.CategoryId },
                BrandId = new List<int> { product.BrandId },
                GenderId = new List<int> { product.GenderId },

                SizeIds = product.Sizes?.Select(s => s.Id).ToList() ?? new List<int>(),
                ColorIds = product.Colors?.Select(c => c.Id).ToList() ?? new List<int>()
            };
        }

        public async Task<IEnumerable<ProductSolrDocument>> SearchSolrAsync(
            int? categoryId,
            int? genderId,
            int? brandId,
            decimal? priceMin,
            decimal? priceMax,
            int? sizeId,
            int? colorId,
            bool? inStock)
        {
            return await _productSearchService.SearchAsync(
                categoryId, genderId, brandId,
                priceMin, priceMax, sizeId, colorId, inStock);
        }
    }
}
