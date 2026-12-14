using Microsoft.EntityFrameworkCore;
using VNC.Application.Interfaces;
using VNC.Application.Models;
using VNC.Application.Models.Admin.Notifications;
using VNC.Domain.Entities;
using VNC.Domain.Enumerations;

namespace VNC.Application.Services
{
    public class AdminNotificationService : IAdminNotificationService
    {
        private const int LowStockThreshold = 10;
        private readonly IAppDbContext _context;

        public AdminNotificationService(IAppDbContext context)
        {
            _context = context;
        }

        public async Task<AdminNotificationListDto> GetNotificationsAsync(GetAdminNotificationsRequest request)
        {
            request.PageNumber = Math.Max(1, request.PageNumber);
            request.PageSize = Math.Clamp(request.PageSize, 1, 100);

            await SyncOperationalNotificationsAsync();

            var query = _context.AdminNotifications.AsNoTracking().AsQueryable();

            if (request.IsRead.HasValue)
            {
                query = query.Where(n => n.IsRead == request.IsRead.Value);
            }

            if (!string.IsNullOrWhiteSpace(request.Type))
            {
                var type = request.Type.Trim().ToLower();
                query = query.Where(n => n.Type.ToLower() == type);
            }

            var items = query
                .OrderByDescending(n => n.CreatedAt)
                .ThenByDescending(n => n.NotificationId)
                .Select(n => new AdminNotificationDto
                {
                    NotificationId = n.NotificationId,
                    Title = n.Title,
                    Message = n.Message,
                    Type = n.Type,
                    ReferenceId = n.ReferenceId,
                    IsRead = n.IsRead,
                    CreatedAt = n.CreatedAt
                });

            var page = await PagedResult<AdminNotificationDto>.CreateAsync(items, request.PageNumber, request.PageSize);
            var unreadCount = await _context.AdminNotifications.CountAsync(n => !n.IsRead);

            return new AdminNotificationListDto
            {
                UnreadCount = unreadCount,
                Page = page
            };
        }

        public async Task<int> GetUnreadCountAsync()
        {
            await SyncOperationalNotificationsAsync();
            return await _context.AdminNotifications.CountAsync(n => !n.IsRead);
        }

        public async Task<bool> MarkAsReadAsync(int notificationId)
        {
            var notification = await _context.AdminNotifications
                .FirstOrDefaultAsync(n => n.NotificationId == notificationId);

            if (notification == null)
            {
                return false;
            }

            if (!notification.IsRead)
            {
                notification.IsRead = true;
                await _context.SaveChangesAsync();
            }

            return true;
        }

        public async Task<int> MarkAllAsReadAsync()
        {
            var unread = await _context.AdminNotifications
                .Where(n => !n.IsRead)
                .ToListAsync();

            if (unread.Count == 0)
            {
                return 0;
            }

            foreach (var notification in unread)
            {
                notification.IsRead = true;
            }

            await _context.SaveChangesAsync();
            return unread.Count;
        }

        private async Task SyncOperationalNotificationsAsync()
        {
            var existingKeys = await _context.AdminNotifications
                .Where(n => n.SourceKey != null)
                .Select(n => n.SourceKey!)
                .ToListAsync();

            var keySet = new HashSet<string>(existingKeys, StringComparer.OrdinalIgnoreCase);
            var toAdd = new List<AdminNotification>();

            var pendingOrders = await _context.Orders
                .AsNoTracking()
                .Where(o => o.OrderStatus == OrderStatusEnum.Pending)
                .OrderByDescending(o => o.OrderDate)
                .Take(50)
                .Select(o => new { o.OrderId, o.OrderCode, o.TotalPayAmount, o.OrderDate })
                .ToListAsync();

            foreach (var order in pendingOrders)
            {
                var sourceKey = $"order:{order.OrderId}";
                if (keySet.Add(sourceKey))
                {
                    toAdd.Add(new AdminNotification
                    {
                        Title = $"Đơn hàng mới {order.OrderCode}",
                        Message = $"Đơn hàng {order.OrderCode} trị giá {order.TotalPayAmount:N0}đ đang chờ xác nhận.",
                        Type = "order",
                        ReferenceId = order.OrderId,
                        SourceKey = sourceKey,
                        IsRead = false,
                        CreatedAt = order.OrderDate
                    });
                }
            }

            var lowStockProducts = await _context.Products
                .AsNoTracking()
                .Where(p => p.IsVisible && p.StockQuantity <= LowStockThreshold)
                .OrderBy(p => p.StockQuantity)
                .Take(50)
                .Select(p => new { p.ProductId, p.ProductName, p.ProductCode, p.StockQuantity })
                .ToListAsync();

            foreach (var product in lowStockProducts)
            {
                var sourceKey = $"lowstock:{product.ProductId}";
                if (keySet.Add(sourceKey))
                {
                    toAdd.Add(new AdminNotification
                    {
                        Title = $"Sắp hết hàng: {product.ProductName}",
                        Message = $"Sản phẩm {product.ProductName} ({product.ProductCode}) chỉ còn {product.StockQuantity} trong kho.",
                        Type = "inventory",
                        ReferenceId = product.ProductId,
                        SourceKey = sourceKey,
                        IsRead = false,
                        CreatedAt = DateTime.Now
                    });
                }
            }

            if (toAdd.Count > 0)
            {
                _context.AdminNotifications.AddRange(toAdd);
                await _context.SaveChangesAsync();
            }
        }
    }
}
