using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VNC.Application.Interfaces;
using VNC.Application.Models;
using VNC.Application.Models.Admin.Notifications;

namespace VNC.Api.Controllers.Admin
{
    [ApiController]
    [Route("api/admin/notifications")]
    [Authorize(Roles = "Admin")]
    public class AdminNotificationController : ControllerBase
    {
        private readonly IAdminNotificationService _notificationService;

        public AdminNotificationController(IAdminNotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [HttpGet]
        public async Task<IActionResult> GetNotifications([FromQuery] GetAdminNotificationsRequest request)
        {
            var result = await _notificationService.GetNotificationsAsync(request);
            return Ok(ApiResponse<AdminNotificationListDto>.Success(result));
        }

        [HttpGet("unread-count")]
        public async Task<IActionResult> GetUnreadCount()
        {
            var count = await _notificationService.GetUnreadCountAsync();
            return Ok(ApiResponse<int>.Success(count));
        }

        [HttpPut("{id}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var success = await _notificationService.MarkAsReadAsync(id);
            if (!success)
            {
                return NotFound(ApiResponse<bool>.Failure("Không tìm thấy thông báo."));
            }

            return Ok(ApiResponse<bool>.Success(true));
        }

        [HttpPut("read-all")]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var updatedCount = await _notificationService.MarkAllAsReadAsync();
            return Ok(ApiResponse<int>.Success(updatedCount));
        }
    }
}
