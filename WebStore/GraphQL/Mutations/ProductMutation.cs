using WebStore.Models;
using WebStore.Services.Interfaces;

namespace WebStore.GraphQL.Mutations
{
    public class ProductMutation
    {
        public Task<Product> CreateProduct(
            Product product,
            [Service] IProductService productService)
            => productService.CreateAsync(product);
    }
}