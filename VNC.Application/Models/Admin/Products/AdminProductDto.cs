using VNC.Application.Models.Products;

namespace VNC.Application.Models.Admin.Products
{
    public class AdminProductDto : ProductDto
    {
        public decimal ImportPrice { get; set; }
    }

    public class AdminProductDetailDto : AdminProductDto
    {
        public string? Description { get; set; }
        public string? NutritionInfo { get; set; }
        public List<string> Images { get; set; } = new();
    }
}
