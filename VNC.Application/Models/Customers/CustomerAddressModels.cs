using System.ComponentModel.DataAnnotations;

namespace VNC.Application.Models.Customers
{
    public class CustomerAddressDto
    {
        public int AddressId { get; set; }
        public int CustomerId { get; set; }
        public string ReceiverName { get; set; } = string.Empty;
        public string ReceiverPhone { get; set; } = string.Empty;
        public string SpecificAddress { get; set; } = string.Empty;
        public string Wards { get; set; } = string.Empty;
        public string District { get; set; } = string.Empty;
        public string Province { get; set; } = string.Empty;
        public string FullAddress => $"{SpecificAddress}, {Wards}, {District}, {Province}";
        public bool IsDefault { get; set; }
    }

    public class SaveCustomerAddressRequest
    {
        [Required(ErrorMessage = "Tên người nhận không được để trống.")]
        [StringLength(100, ErrorMessage = "Tên người nhận không được vượt quá 100 ký tự.")]
        public string ReceiverName { get; set; } = null!;

        [Required(ErrorMessage = "Số điện thoại người nhận không được để trống.")]
        [StringLength(15, ErrorMessage = "Số điện thoại không được vượt quá 15 ký tự.")]
        public string ReceiverPhone { get; set; } = null!;

        [Required(ErrorMessage = "Địa chỉ cụ thể không được để trống.")]
        [StringLength(255, ErrorMessage = "Địa chỉ cụ thể không được vượt quá 255 ký tự.")]
        public string SpecificAddress { get; set; } = null!;

        [Required(ErrorMessage = "Phường/Xã không được để trống.")]
        [StringLength(100, ErrorMessage = "Phường/Xã không được vượt quá 100 ký tự.")]
        public string Wards { get; set; } = null!;

        [Required(ErrorMessage = "Quận/Huyện không được để trống.")]
        [StringLength(100, ErrorMessage = "Quận/Huyện không được vượt quá 100 ký tự.")]
        public string District { get; set; } = null!;

        [Required(ErrorMessage = "Tỉnh/Thành phố không được để trống.")]
        [StringLength(100, ErrorMessage = "Tỉnh/Thành phố không được vượt quá 100 ký tự.")]
        public string Province { get; set; } = null!;

        public bool IsDefault { get; set; } = false;
    }
}
