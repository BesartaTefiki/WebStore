using SolrNet;
using SolrNet.Commands.Parameters;
using WebStore.Search.Models;

namespace WebStore.Search.Services
{
    public class ProductSearchService : IProductSearchService
    {
        private readonly ISolrOperations<ProductSolrDocument> _solr;

        public ProductSearchService(ISolrOperations<ProductSolrDocument> solr)
        {
            _solr = solr;
        }

        public async Task IndexAsync(ProductSolrDocument product)
        {
            _solr.Add(product);
            _solr.Commit();
            await Task.CompletedTask;
        }

        public async Task DeleteAsync(int productId)
        {
            _solr.Delete(productId.ToString());
            _solr.Commit();
            await Task.CompletedTask;
        }

        public async Task<IEnumerable<ProductSolrDocument>> SearchAsync(
            int? categoryId,
            int? genderId,
            int? brandId,
            decimal? priceMin,
            decimal? priceMax,
            int? sizeId,
            int? colorId,
            bool? inStock)
        {
            var queries = new List<ISolrQuery>();

            if (categoryId.HasValue)
                queries.Add(new SolrQueryByField(
                    "categoryId",
                    categoryId.Value.ToString()));

            if (genderId.HasValue)
                queries.Add(new SolrQueryByField(
                    "genderId",
                    genderId.Value.ToString()));

            if (brandId.HasValue)
                queries.Add(new SolrQueryByField(
                    "brandId",
                    brandId.Value.ToString()));

            if (sizeId.HasValue)
                queries.Add(new SolrQueryByField(
                    "sizeIds",
                    sizeId.Value.ToString()));

            if (colorId.HasValue)
                queries.Add(new SolrQueryByField(
                    "colorIds",
                    colorId.Value.ToString()));

        
            if (priceMin.HasValue || priceMax.HasValue)
            {
                var min = priceMin ?? decimal.MinValue;
                var max = priceMax ?? decimal.MaxValue;

                queries.Add(new SolrQueryByRange<decimal>(
                    "price",
                    min,
                    max
                ));
            }

       
            if (inStock == true)
            {
                queries.Add(new SolrQuery("quantity:[1 TO *]"));
            }

            ISolrQuery finalQuery =
                queries.Count == 0
                    ? SolrQuery.All
                    : new SolrMultipleCriteriaQuery(
                        queries,
                        "AND"
                      );

            var results = _solr.Query(
                finalQuery,
                new QueryOptions
                {
                    Rows = 100
                });

            return await Task.FromResult(results);
        }
    }
}
