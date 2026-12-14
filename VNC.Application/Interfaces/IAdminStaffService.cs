using VNC.Application.Models;
using VNC.Application.Models.Admin.Staffs;

namespace VNC.Application.Interfaces
{
    public interface IAdminStaffService
    {
        Task<PagedResult<AdminStaffDto>> GetStaffsAsync(GetAdminStaffsRequest request);
        Task<AdminStaffDto?> GetStaffByIdAsync(int id);
        Task<AdminStaffDto> CreateStaffAsync(CreateStaffRequest request);
        Task<bool> UpdateStaffAsync(int id, UpdateStaffRequest request);
        Task<bool> LockStaffAsync(int id);
        Task<bool> UnlockStaffAsync(int id);
        Task<List<AdminRoleDto>> GetRolesAsync();
    }
}
