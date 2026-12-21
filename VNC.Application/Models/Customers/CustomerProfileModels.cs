using System.ComponentModel.DataAnnotations;

namespace VNC.Application.Models.Customers
{
    public class CustomerProfileDto
    {
        public int CustomerId { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public string? Gender { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class UpdateCustomerProfileRequest
    {
        [StringLength(100, ErrorMessage = "Họ tên không được vượt quá 100 ký tự.")]
        public string? FullName { get; set; }

        [EmailAddress(ErrorMessage = "Định dạng Email không hợp lệ.")]
        [StringLength(100, ErrorMessage = "Email không được vượt quá 100 ký tự.")]
        public string? Email { get; set; }

        [StringLength(10, ErrorMessage = "Giới tính không được vượt quá 10 ký tự.")]
        public string? Gender { get; set; }

        public DateTime? DateOfBirth { get; set; }
    }
}
