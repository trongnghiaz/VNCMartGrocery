using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VNC.Application.Interfaces;
using VNC.Application.Models;
using VNC.Application.Models.Admin;
using VNC.Domain.Enumerations;

namespace VNC.Application.Services
{
    public class AdminDashboardService : IAdminDashboardService
    {
        private readonly IAppDbContext _context;

        public AdminDashboardService(IAppDbContext context)
        {
            _context = context;
        }

        public async Task<DashboardSummaryDto> GetSummaryAsync(int lowStockThreshold = 10)
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);
            var currentPeriodStart = today.AddDays(-29);
            var previousPeriodStart = today.AddDays(-59);

            var totalRevenue = await _context.Orders
                .Where(o => o.OrderStatus != OrderStatusEnum.Cancelled)
                .SumAsync(o => o.TotalPayAmount);

            var totalOrders = await _context.Orders.CountAsync();

            var todayOrders = await _context.Orders
                .CountAsync(o => o.OrderDate >= today && o.OrderDate < tomorrow);

            var pendingOrders = await _context.Orders
                .CountAsync(o => o.OrderStatus == OrderStatusEnum.Pending);

            var processingOrders = await _context.Orders
                .CountAsync(o => o.OrderStatus == OrderStatusEnum.Processing);

            var shippedOrders = await _context.Orders
                .CountAsync(o => o.OrderStatus == OrderStatusEnum.Shipped);

            var deliveredOrders = await _context.Orders
                .CountAsync(o => o.OrderStatus == OrderStatusEnum.Delivered);

            var cancelledOrders = await _context.Orders
                .CountAsync(o => o.OrderStatus == OrderStatusEnum.Cancelled);

            var currentPeriodRevenue = await _context.Orders
                .Where(o => o.OrderDate >= currentPeriodStart
                         && o.OrderDate < tomorrow
                         && o.OrderStatus != OrderStatusEnum.Cancelled)
                .SumAsync(o => o.TotalPayAmount);

            var previousPeriodRevenue = await _context.Orders
                .Where(o => o.OrderDate >= previousPeriodStart
                         && o.OrderDate < currentPeriodStart
                         && o.OrderStatus != OrderStatusEnum.Cancelled)
                .SumAsync(o => o.TotalPayAmount);

            var currentPeriodOrders = await _context.Orders
                .CountAsync(o => o.OrderDate >= currentPeriodStart && o.OrderDate < tomorrow);

            var previousPeriodOrders = await _context.Orders
                .CountAsync(o => o.OrderDate >= previousPeriodStart && o.OrderDate < currentPeriodStart);

            var totalCustomers = await _context.Customers.CountAsync();

            var totalProducts = await _context.Products.CountAsync();

            var lowStockProducts = await _context.Products
                .CountAsync(p => p.StockQuantity <= lowStockThreshold);

            return new DashboardSummaryDto
            {
                TotalRevenue = totalRevenue,
                TotalOrders = totalOrders,
                TodayOrders = todayOrders,
                PendingOrders = pendingOrders,
                ProcessingOrders = processingOrders,
                ShippedOrders = shippedOrders,
                DeliveredOrders = deliveredOrders,
                CancelledOrders = cancelledOrders,
                TotalCustomers = totalCustomers,
                TotalProducts = totalProducts,
                LowStockProducts = lowStockProducts,
                RevenueGrowthPercent = CalculateGrowthPercent(currentPeriodRevenue, previousPeriodRevenue),
                OrdersGrowthPercent = CalculateGrowthPercent(currentPeriodOrders, previousPeriodOrders)
            };
        }

        public async Task<List<RevenueChartDto>> GetRevenueChartAsync(DateTime? fromDate, DateTime? toDate)
        {
            var from = fromDate?.Date ?? DateTime.Today.AddDays(-30);
            var to = toDate?.Date.AddDays(1) ?? DateTime.Today.AddDays(1);

            return await _context.Orders
                .Where(o => o.OrderDate >= from
                         && o.OrderDate < to
                         && o.OrderStatus != OrderStatusEnum.Cancelled)
                .GroupBy(o => o.OrderDate.Date)
                .Select(g => new RevenueChartDto
                {
                    Date = g.Key,
                    Revenue = g.Sum(o => o.TotalPayAmount),
                    OrderCount = g.Count()
                })
                .OrderBy(x => x.Date)
                .ToListAsync();
        }

        public async Task<byte[]> ExportRevenueReportCsvAsync(DateTime? fromDate, DateTime? toDate)
        {
            var rows = await GetRevenueChartAsync(fromDate, toDate);
            var sb = new StringBuilder();
            sb.AppendLine("Ngày,Số đơn hàng,Doanh thu (VNĐ)");

            foreach (var row in rows)
            {
                sb.AppendLine(string.Format(
                    CultureInfo.InvariantCulture,
                    "{0:yyyy-MM-dd},{1},{2:0.##}",
                    row.Date,
                    row.OrderCount,
                    row.Revenue));
            }

            var totalOrders = rows.Sum(r => r.OrderCount);
            var totalRevenue = rows.Sum(r => r.Revenue);
            sb.AppendLine(string.Format(
                CultureInfo.InvariantCulture,
                "Tổng cộng,{0},{1:0.##}",
                totalOrders,
                totalRevenue));

            return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        }

        public async Task<List<TopProductDto>> GetTopProductsAsync(int top = 5)
        {
            top = Math.Clamp(top, 1, 50);

            var topSales = await _context.OrderItems.AsNoTracking()
                .Where(oi => oi.Order.OrderStatus != OrderStatusEnum.Cancelled)
                .GroupBy(oi => oi.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    FallbackProductName = g.Max(x => x.ProductName),
                    TotalQuantitySold = g.Sum(x => x.Quantity),
                    TotalRevenue = g.Sum(x => x.Amount)
                })
                .OrderByDescending(x => x.TotalQuantitySold)
                .Take(top)
                .ToListAsync();

            if (topSales.Count == 0)
            {
                return new List<TopProductDto>();
            }

            var productIds = topSales.Select(x => x.ProductId).ToList();
            var products = await _context.Products.AsNoTracking()
                .Where(p => productIds.Contains(p.ProductId))
                .ToDictionaryAsync(p => p.ProductId);

            return topSales.Select(x =>
            {
                products.TryGetValue(x.ProductId, out var product);
                return new TopProductDto
                {
                    ProductId = x.ProductId,
                    ProductName = product?.ProductName ?? x.FallbackProductName ?? string.Empty,
                    ThumbnailUrl = product?.ThumbnailUrl,
                    TotalQuantitySold = x.TotalQuantitySold,
                    TotalRevenue = x.TotalRevenue
                };
            }).ToList();
        }

        public async Task<List<RecentOrderDto>> GetRecentOrdersAsync(int take = 10)
        {
            take = Math.Clamp(take, 1, 50);

            var orders = await _context.Orders.AsNoTracking()
                .Include(o => o.Customer)
                .OrderByDescending(o => o.OrderDate)
                .Take(take)
                .ToListAsync();

            return orders.Select(MapToRecentOrderDto).ToList();
        }

        public async Task<PagedResult<RecentOrderDto>> GetRecentOrdersPagedAsync(int pageNumber = 1, int pageSize = 10)
        {
            pageNumber = Math.Max(1, pageNumber);
            pageSize = Math.Clamp(pageSize, 1, 50);

            var query = _context.Orders.AsNoTracking()
                .Include(o => o.Customer)
                .OrderByDescending(o => o.OrderDate);

            var totalCount = await query.CountAsync();
            var orders = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<RecentOrderDto>
            {
                Items = orders.Select(MapToRecentOrderDto).ToList(),
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }

        private static RecentOrderDto MapToRecentOrderDto(Domain.Entities.Order o)
        {
            return new RecentOrderDto
            {
                OrderId = o.OrderId,
                OrderCode = o.OrderCode,
                CustomerId = o.CustomerId,
                CustomerName = o.Customer.FullName,
                CustomerEmail = o.Customer.Email,
                OrderDate = o.OrderDate,
                OrderStatus = o.OrderStatus.Name,
                PaymentStatus = o.PaymentStatus.Name,
                TotalPayAmount = o.TotalPayAmount
            };
        }

        internal static decimal CalculateGrowthPercent(decimal current, decimal previous)
        {
            if (previous == 0)
            {
                return current > 0 ? 100m : 0m;
            }

            return Math.Round((current - previous) / previous * 100m, 1);
        }
    }
}
