namespace VNC.Application.Models.Admin.Orders
{
    public class AdminOrderSummaryDto
    {
        public int TotalOrders { get; set; }
        public int TodayOrders { get; set; }
        public int PendingOrders { get; set; }
        public int ProcessingOrders { get; set; }
        public int ShippedOrders { get; set; }
        public int DeliveredOrders { get; set; }
        public int CancelledOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal TodayRevenue { get; set; }
        public decimal OrdersGrowthPercent { get; set; }
        public decimal RevenueGrowthPercent { get; set; }
    }
}
