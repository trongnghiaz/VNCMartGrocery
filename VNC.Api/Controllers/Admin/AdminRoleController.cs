using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VNC.Application.Interfaces;
using VNC.Application.Models;
using VNC.Application.Models.Admin.Staffs;

namespace VNC.Api.Controllers.Admin
{
    [ApiController]
    [Route("api/admin/roles")]
    [Authorize(Roles = "Admin")]
    public class AdminRoleController : ControllerBase
    {
        private readonly IAdminStaffService _adminStaffService;

        public AdminRoleController(IAdminStaffService adminStaffService)
        {
            _adminStaffService = adminStaffService;
        }

        [HttpGet]
        public async Task<IActionResult> GetRoles()
        {
            var roles = await _adminStaffService.GetRolesAsync();
            return Ok(ApiResponse<List<AdminRoleDto>>.Success(roles));
        }
    }
}
