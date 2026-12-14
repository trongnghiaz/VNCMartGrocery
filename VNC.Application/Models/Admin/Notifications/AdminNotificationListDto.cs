namespace VNC.Application.Models.Admin.Notifications
{
    public class AdminNotificationListDto
    {
        public int UnreadCount { get; set; }
        public PagedResult<AdminNotificationDto> Page { get; set; } = new();
    }
}
