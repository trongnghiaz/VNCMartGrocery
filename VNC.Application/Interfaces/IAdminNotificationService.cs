using VNC.Application.Models.Admin.Notifications;

namespace VNC.Application.Interfaces
{
    public interface IAdminNotificationService
    {
        Task<AdminNotificationListDto> GetNotificationsAsync(GetAdminNotificationsRequest request);
        Task<int> GetUnreadCountAsync();
        Task<bool> MarkAsReadAsync(int notificationId);
        Task<int> MarkAllAsReadAsync();
    }
}
