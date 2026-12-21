

namespace VNC.Application.Models.Products
{
    public class ProductDetailDto : ProductDto
    {
        public string? Description { get; set; }
        public string? NutritionInfo { get; set; }
        public List<string> Images { get; set; } = new();
    }
}
