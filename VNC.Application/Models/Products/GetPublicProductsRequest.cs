using System.ComponentModel.DataAnnotations;

namespace VNC.Application.Models.Products
{
    public class GetPublicProductsRequest
    {
        public string? SearchTerm { get; set; }

        public int? CategoryId { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Giá tối thiểu không hợp lệ.")]
        public decimal? MinPrice { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Giá tối đa không hợp lệ.")]
        public decimal? MaxPrice { get; set; }

        /// <summary>
        /// Giá trị hỗ trợ: newest (mặc định), price_asc, price_desc, rating_desc
        /// </summary>
        public string? SortBy { get; set; }

        public string? Tag { get; set; }

        [Range(1, int.MaxValue)]
        public int PageNumber { get; set; } = 1;

        [Range(1, 100)]
        public int PageSize { get; set; } = 10;
    }
}
