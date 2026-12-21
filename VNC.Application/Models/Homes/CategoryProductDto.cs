
using VNC.Application.Models.Products;

namespace VNC.Application.Models.Homes
{
    public class CategoryProductDto
    {
        public int CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public string Slug { get; set; } = string.Empty;
        public int ProductCount { get; set; }
        public List<ProductDto> Products { get; set; } = new List<ProductDto>();
    }
}
