namespace VNC.Application.Models.Admin.Staffs
{
    public class AdminRoleDto
    {
        public int RoleId { get; set; }
        public string RoleName { get; set; } = null!;
        public string? Description { get; set; }
    }
}
