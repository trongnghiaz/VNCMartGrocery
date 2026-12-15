using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VNC.Application.Interfaces;
using VNC.Application.Models;
using VNC.Application.Models.Admin.Support;

namespace VNC.Api.Controllers.Admin
{
    [ApiController]
    [Route("api/admin/support")]
    [Authorize(Roles = "Admin")]
    public class AdminSupportController : ControllerBase
    {
        private readonly ISupportService _supportService;
        private readonly IUserContextService _userContextService;

        public AdminSupportController(ISupportService supportService, IUserContextService userContextService)
        {
            _supportService = supportService;
            _userContextService = userContextService;
        }

        [HttpGet]
        public async Task<IActionResult> GetTickets([FromQuery] GetSupportTicketsRequest request)
        {
            var result = await _supportService.GetTicketsAsync(request);
            return Ok(ApiResponse<PagedResult<SupportTicketDto>>.Success(result));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var ticket = await _supportService.GetTicketByIdAsync(id);
            if (ticket == null)
            {
                return NotFound(ApiResponse<SupportTicketDetailDto>.Failure("Không tìm thấy yêu cầu hỗ trợ."));
            }

            return Ok(ApiResponse<SupportTicketDetailDto>.Success(ticket));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateSupportTicketRequest request)
        {
            var result = await _supportService.CreateTicketAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = result.TicketId }, ApiResponse<SupportTicketDetailDto>.Success(result, 201));
        }

        [HttpPut("{id}/reply")]
        public async Task<IActionResult> Reply(int id, [FromBody] ReplySupportTicketRequest request)
        {
            var staffId = _userContextService.GetUserId();
            var success = await _supportService.ReplyTicketAsync(id, request, staffId);
            if (!success)
            {
                return NotFound(ApiResponse<bool>.Failure("Không tìm thấy yêu cầu hỗ trợ để phản hồi."));
            }

            return Ok(ApiResponse<bool>.Success(true));
        }

        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateSupportTicketStatusRequest request)
        {
            var success = await _supportService.UpdateTicketStatusAsync(id, request.Status);
            if (!success)
            {
                return NotFound(ApiResponse<bool>.Failure("Không tìm thấy yêu cầu hỗ trợ để cập nhật trạng thái."));
            }

            return Ok(ApiResponse<bool>.Success(true));
        }
    }
}
