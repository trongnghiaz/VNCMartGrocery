using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VNC.Application.Interfaces;
using VNC.Application.Models;
using VNC.Application.Models.Admin.Staffs;

namespace VNC.Api.Controllers.Admin
{
    [ApiController]
    [Route("api/admin/staffs")]
    [Authorize(Roles = "Admin")]
    public class AdminStaffController : ControllerBase
    {
        private readonly IAdminStaffService _adminStaffService;

        public AdminStaffController(IAdminStaffService adminStaffService)
        {
            _adminStaffService = adminStaffService;
        }

        [HttpGet]
        public async Task<IActionResult> GetStaffs([FromQuery] GetAdminStaffsRequest request)
        {
            var result = await _adminStaffService.GetStaffsAsync(request);
            return Ok(ApiResponse<PagedResult<AdminStaffDto>>.Success(result));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var staff = await _adminStaffService.GetStaffByIdAsync(id);

            if (staff == null)
            {
                return NotFound(ApiResponse<AdminStaffDto>.Failure("Không tìm thấy nhân viên."));
            }

            return Ok(ApiResponse<AdminStaffDto>.Success(staff));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateStaffRequest request)
        {
            var result = await _adminStaffService.CreateStaffAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = result.StaffId }, ApiResponse<AdminStaffDto>.Success(result, 201));
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateStaffRequest request)
        {
            var success = await _adminStaffService.UpdateStaffAsync(id, request);

            if (!success)
            {
                return NotFound(ApiResponse<bool>.Failure("Không tìm thấy nhân viên để cập nhật."));
            }

            return Ok(ApiResponse<bool>.Success(true));
        }

        [HttpPut("{id}/lock")]
        public async Task<IActionResult> LockStaff(int id)
        {
            var success = await _adminStaffService.LockStaffAsync(id);

            if (!success)
            {
                return NotFound(ApiResponse<bool>.Failure("Không tìm thấy nhân viên để khóa."));
            }

            return Ok(ApiResponse<bool>.Success(true));
        }

        [HttpPut("{id}/unlock")]
        public async Task<IActionResult> UnlockStaff(int id)
        {
            var success = await _adminStaffService.UnlockStaffAsync(id);

            if (!success)
            {
                return NotFound(ApiResponse<bool>.Failure("Không tìm thấy nhân viên để mở khóa."));
            }

            return Ok(ApiResponse<bool>.Success(true));
        }
    }
}
