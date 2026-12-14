using System.ComponentModel.DataAnnotations;

namespace VNC.Application.Models.Admin.Staffs
{
    public class UpdateStaffRequest
    {
        [Required(ErrorMessage = "Họ tên không được để trống.")]
        [StringLength(100)]
        public string FullName { get; set; } = null!;

        [Required(ErrorMessage = "Email không được để trống.")]
        [StringLength(100)]
        [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
        public string Email { get; set; } = null!;

        [StringLength(100)]
        public string? Password { get; set; }

        [Required(ErrorMessage = "Vai trò không được để trống.")]
        public int RoleId { get; set; }

        [StringLength(500)]
        public string? AvatarUrl { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
