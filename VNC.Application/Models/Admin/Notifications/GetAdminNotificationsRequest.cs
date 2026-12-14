namespace VNC.Application.Models.Admin.Notifications
{
    public class GetAdminNotificationsRequest
    {
        public bool? IsRead { get; set; }
        public string? Type { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
