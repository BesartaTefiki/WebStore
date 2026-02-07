using Microsoft.EntityFrameworkCore;
using WebStore.Data;
using WebStore.Models;
using WebStore.Repositories.Interfaces;
using WebStore.Exceptions;

namespace WebStore.Repositories.Implementations
{
    public class ProductRepository : IProductRepository
    {
        private readonly WebStoreContext _context;

        public ProductRepository(WebStoreContext context)
        {
            _context = context;
        }

        public async Task<Product?> GetProductById(int id)
        {
            try
            {
                return await _context.Products
                    .AsNoTracking()
                    .Include(p => p.Category)
                    .Include(p => p.Brand)
                    .Include(p => p.Gender)
                    .Include(p => p.Sizes)
                    .Include(p => p.Colors)
                    .FirstOrDefaultAsync(p =>
                        p.Id == id &&
                        p.Category != null &&
                        p.Brand != null &&
                        p.Gender != null);
            }
            catch (Exception ex)
            {
                throw new RepositoryException(
                    $"Error retrieving product with id {id}", ex);
            }
        }

        public async Task<IEnumerable<Product>> GetAllProducts()
        {
            try
            {
                return await _context.Products
                    .AsNoTracking()
                    .Include(p => p.Category)
                    .Include(p => p.Brand)
                    .Include(p => p.Gender)
                    .Include(p => p.Sizes)
                    .Include(p => p.Colors)
                    .Where(p =>
                        p.Category != null &&
                        p.Brand != null &&
                        p.Gender != null)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                throw new RepositoryException(
                    "Error retrieving all products", ex);
            }
        }

        public async Task<IEnumerable<Product>> GetOutOfStockProducts()
        {
            try
            {
                return await _context.Products
                    .AsNoTracking()
                    .Where(p => p.Quantity <= 0)
                    .Include(p => p.Category)
                    .Include(p => p.Brand)
                    .Include(p => p.Gender)
                    .Include(p => p.Sizes)
                    .Include(p => p.Colors)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                throw new RepositoryException(
                    "Error retrieving out-of-stock products", ex);
            }
        }

        public async Task<IEnumerable<Product>> GetProductsByColor(string color)
        {
            try
            {
                return await _context.Products
                    .AsNoTracking()
                    .Include(p => p.Colors)
                    .Where(p => p.Colors.Any(c =>
                        c.Name.ToLower() == color.ToLower()))
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                throw new RepositoryException(
                    $"Error retrieving products by color {color}", ex);
            }
        }

        public async Task<IEnumerable<Product>> GetProductsByBrand(string brand)
        {
            try
            {
                return await _context.Products
                    .AsNoTracking()
                    .Include(p => p.Brand)
                    .Where(p =>
                        p.Brand != null &&
                        p.Brand.Name.ToLower() == brand.ToLower())
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                throw new RepositoryException(
                    $"Error retrieving products by brand {brand}", ex);
            }
        }

        public async Task<IEnumerable<Product>> GetProductsByCategory(string category)
        {
            try
            {
                return await _context.Products
                    .AsNoTracking()
                    .Include(p => p.Category)
                    .Where(p =>
                        p.Category != null &&
                        p.Category.Name.ToLower() == category.ToLower())
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                throw new RepositoryException(
                    $"Error retrieving products by category {category}", ex);
            }
        }

        public async Task<IEnumerable<Product>> GetProductsByGender(string gender)
        {
            try
            {
                return await _context.Products
                    .AsNoTracking()
                    .Include(p => p.Gender)
                    .Where(p =>
                        p.Gender != null &&
                        p.Gender.Name.ToLower() == gender.ToLower())
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                throw new RepositoryException(
                    $"Error retrieving products by gender {gender}", ex);
            }
        }

        public async Task<IEnumerable<Product>> GetProductsBySize(string size)
        {
            try
            {
                return await _context.Products
                    .AsNoTracking()
                    .Include(p => p.Sizes)
                    .Where(p => p.Sizes.Any(s =>
                        s.Name.ToLower() == size.ToLower()))
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                throw new RepositoryException(
                    $"Error retrieving products by size {size}", ex);
            }
        }

        public async Task<IEnumerable<Product>> FindByPriceRange(
            decimal minPrice,
            decimal maxPrice)
        {
            try
            {
                return await _context.Products
                    .AsNoTracking()
                    .Where(p =>
                        p.Price >= minPrice &&
                        p.Price <= maxPrice)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                throw new RepositoryException(
                    "Error retrieving products by price range", ex);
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
                var query = _context.Products
                    .AsNoTracking()
                    .Include(p => p.Category)
                    .Include(p => p.Brand)
                    .Include(p => p.Gender)
                    .Include(p => p.Sizes)
                    .Include(p => p.Colors)
                    .AsQueryable();

                if (categoryId.HasValue)
                    query = query.Where(p => p.CategoryId == categoryId);

                if (genderId.HasValue)
                    query = query.Where(p => p.GenderId == genderId);

                if (brandId.HasValue)
                    query = query.Where(p => p.BrandId == brandId);

                if (sizeId.HasValue)
                    query = query.Where(p => p.Sizes.Any(s => s.Id == sizeId));

                if (colorId.HasValue)
                    query = query.Where(p => p.Colors.Any(c => c.Id == colorId));

                if (priceMin.HasValue)
                    query = query.Where(p => p.Price >= priceMin);

                if (priceMax.HasValue)
                    query = query.Where(p => p.Price <= priceMax);

                if (inStock == true)
                    query = query.Where(p => p.Quantity > 0);

                return await query.ToListAsync();
            }
            catch (Exception ex)
            {
                throw new RepositoryException(
                    "Error performing product search", ex);
            }
        }

        public async Task AddProduct(Product product)
        {
            try
            {
                if (product.Sizes != null)
                    foreach (var size in product.Sizes)
                        _context.Attach(size);

                if (product.Colors != null)
                    foreach (var color in product.Colors)
                        _context.Attach(color);

                await _context.Products.AddAsync(product);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                throw new RepositoryException(
                    "Error adding product", ex);
            }
        }

        public async Task UpdateProduct(Product product)
        {
            try
            {
                _context.Products.Update(product);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                throw new RepositoryException(
                    $"Error updating product with id {product.Id}", ex);
            }
        }

        public async Task DeleteProduct(int productId)
        {
            try
            {
                var existing = await _context.Products.FindAsync(productId);
                if (existing != null)
                {
                    _context.Products.Remove(existing);
                    await _context.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                throw new RepositoryException(
                    $"Error deleting product with id {productId}", ex);
            }
        }
    }
}
