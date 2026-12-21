using VNC.Application.Models;
using VNC.Application.Models.Orders;

namespace VNC.Application.Interfaces
{
    public interface IOrderService
    {
        // Hàm xử lý sinh mã đơn hàng tiếp theo trong ngày
        Task<string> GenerateOrderCodeAsync(string storeCode, string branchCode);

        Task<string> CreateOrderAsync(CreateOrderDto dto, int customerId);
        Task<QrPaymentResultDto> GenerateOrderQrPaymentAsync(string orderCode, int customerId);
        Task<PagedResult<CustomerOrderDto>> GetCustomerOrdersAsync(int customerId, GetCustomerOrdersRequest request);
        Task<CustomerOrderDetailDto?> GetCustomerOrderByCodeAsync(int customerId, string orderCode);
        Task<bool> CancelOrderAsync(int customerId, string orderCode);
    }
}
