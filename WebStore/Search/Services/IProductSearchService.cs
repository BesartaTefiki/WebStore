using WebStore.Search.Models;

namespace WebStore.Search.Services
{
    public interface IProductSearchService
    {
        Task IndexAsync(ProductSolrDocument product);
        Task DeleteAsync(int productId);
        Task<IEnumerable<ProductSolrDocument>> SearchAsync(
            int? categoryId,
            int? genderId,
            int? brandId,
            decimal? priceMin,
            decimal? priceMax,
            int? sizeId,
            int? colorId,
            bool? inStock
        );
    }
}
