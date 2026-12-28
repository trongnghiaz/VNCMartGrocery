namespace VNC.Application.Models.Products
{
    public class ProductImportRow
    {
        public string ProductCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public decimal Price { get; set; }
        public decimal? OriginalPrice { get; set; }
        public decimal? ImportPrice { get; set; }
        public string? Description { get; set; }
        public string? ThumbnailUrl { get; set; }
        public string? Unit { get; set; }
        public string? NutritionInfo { get; set; }
        public string? Tags { get; set; }
        public int StockQuantity { get; set; }
        public bool IsVisible { get; set; } = true;
    }
}
