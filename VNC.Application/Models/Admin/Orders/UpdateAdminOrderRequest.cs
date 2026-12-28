using System.ComponentModel.DataAnnotations;

namespace VNC.Application.Models.Admin.Orders
{
    public class UpdateAdminOrderRequest
    {
        [Required]
        [StringLength(100)]
        public string ReceiverName { get; set; } = null!;

        [Required]
        [StringLength(15)]
        public string ReceiverPhone { get; set; } = null!;

        [Required]
        [StringLength(500)]
        public string ShippingAddress { get; set; } = null!;

        [StringLength(500)]
        public string? Note { get; set; }

        [Range(0, double.MaxValue)]
        public decimal? DiscountAmount { get; set; }

        [Range(0, double.MaxValue)]
        public decimal? ShippingFee { get; set; }

        public List<UpdateAdminOrderItemRequest>? Items { get; set; }
    }

    public class UpdateAdminOrderItemRequest
    {
        [Required]
        public int ProductId { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Số lượng phải lớn hơn 0.")]
        public int Quantity { get; set; }
    }
}
