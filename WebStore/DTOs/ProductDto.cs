public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public int Quantity { get; set; }

    public string Category { get; set; } = "";
    public string Brand { get; set; } = "";
    public string Gender { get; set; } = "";

    public List<string> Sizes { get; set; } = new();
    public List<string> Colors { get; set; } = new();
}