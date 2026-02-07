using WebStore.Models;
using WebStore.Services.Interfaces;

namespace WebStore.GraphQL.Queries
{
    public class ProductQuery
    {
        public Task<IEnumerable<Product>> GetProducts(
            [Service] IProductService productService)
            => productService.GetAllAsync();

        public Task<Product?> GetProductById(
            int id,
            [Service] IProductService productService)
            => productService.GetByIdAsync(id);
    }
}
