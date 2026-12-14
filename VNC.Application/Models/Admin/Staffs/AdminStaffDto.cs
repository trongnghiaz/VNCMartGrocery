namespace VNC.Application.Models.Admin.Staffs
{
    public class AdminStaffDto
    {
        public int StaffId { get; set; }
        public string FullName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string? AvatarUrl { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public int RoleId { get; set; }
        public string RoleName { get; set; } = null!;
    }
}
