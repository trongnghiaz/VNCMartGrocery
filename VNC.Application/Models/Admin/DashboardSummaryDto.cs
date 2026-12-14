

namespace VNC.Application.Models.Admin
{
    public class DashboardSummaryDto
    {
        public decimal TotalRevenue { get; set; }

        public int TotalOrders { get; set; }

        public int TodayOrders { get; set; }

        public int PendingOrders { get; set; }

        public int ProcessingOrders { get; set; }

        public int ShippedOrders { get; set; }

        public int DeliveredOrders { get; set; }

        public int CancelledOrders { get; set; }

        public int TotalCustomers { get; set; }

        public int TotalProducts { get; set; }

        public int LowStockProducts { get; set; }

        public decimal RevenueGrowthPercent { get; set; }

        public decimal OrdersGrowthPercent { get; set; }
    }
}
