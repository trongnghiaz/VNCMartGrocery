
namespace VNC.Application.Models.Products
{
    public class ProductDto
    {
        public int ProductId { get; set; }
        public string ProductCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public decimal Price { get; set; } // Giá bán hiện tại
        public decimal? OriginalPrice { get; set; } // Giá gốc trước khi giảm (nếu có)
        public string? ThumbnailUrl { get; set; }
        public string? Unit { get; set; } // Đơn vị tính / quy cách (ví dụ: 500g, 1L, hộp 250g)
        public List<string> Tags { get; set; } = new(); // Nhãn phân loại (Fresh, Organic, Hot Deal...)
        public int StockQuantity { get; set; }
        public decimal RatingAverage { get; set; }
        public int ReviewCount { get; set; }
        public bool IsAvailable => StockQuantity > 0; // Thuộc tính tự tính toán
        public bool IsVisible { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
    }
}
