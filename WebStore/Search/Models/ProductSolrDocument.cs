using SolrNet.Attributes;
using System.Collections.Generic;

namespace WebStore.Search.Models
{
    public class ProductSolrDocument
    {
        [SolrUniqueKey("id")]
        public int Id { get; set; }

        [SolrField("name")]
        public ICollection<string> Name { get; set; } = new List<string>();

        [SolrField("description")]
        public ICollection<string>? Description { get; set; }

        [SolrField("price")]
        public decimal Price { get; set; }

        [SolrField("quantity")]
        public ICollection<int> Quantity { get; set; } = new List<int>();

        [SolrField("categoryId")]
        public ICollection<int> CategoryId { get; set; } = new List<int>();

        [SolrField("brandId")]
        public ICollection<int> BrandId { get; set; } = new List<int>();

        [SolrField("genderId")]
        public ICollection<int> GenderId { get; set; } = new List<int>();

        [SolrField("sizeIds")]
        public ICollection<int> SizeIds { get; set; } = new List<int>();

        [SolrField("colorIds")]
        public ICollection<int> ColorIds { get; set; } = new List<int>();
    }
}
