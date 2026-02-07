using WebStore.DTOs;

public class ProductResourceDto
{
    public ProductDto Product { get; set; } = default!;
    public List<LinkDto> Links { get; set; } = new();
}
