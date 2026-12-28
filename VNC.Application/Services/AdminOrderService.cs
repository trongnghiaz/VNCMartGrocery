using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VNC.Application.Interfaces;
using VNC.Application.Models;
using VNC.Application.Models.Admin.Orders;
using VNC.Domain.Entities;
using VNC.Domain.Enumerations;

namespace VNC.Application.Services
{
    public class AdminOrderService : IAdminOrderService
    {
        private readonly IAppDbContext _context;

        public AdminOrderService(IAppDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<AdminOrderDto>> GetOrdersAsync(GetAdminOrdersRequest request)
        {
            request.PageNumber = Math.Max(1, request.PageNumber);
            request.PageSize = Math.Clamp(request.PageSize, 1, 100);

            var query = BuildFilteredOrdersQuery(request);

            var items = query
                .OrderByDescending(o => o.OrderDate)
                .Select(o => new AdminOrderDto
                {
                    OrderId = o.OrderId,
                    OrderCode = o.OrderCode,
                    CustomerId = o.CustomerId,
                    CustomerName = o.Customer.FullName,
                    CustomerEmail = o.Customer.Email,
                    OrderDate = o.OrderDate,
                    OrderStatus = o.OrderStatus.Name,
                    PaymentMethod = o.PaymentMethod.Name,
                    PaymentStatus = o.PaymentStatus.Name,
                    TotalOriginalAmount = o.TotalOriginalAmount,
                    TotalImportPrice = o.TotalImportPrice,
                    DiscountAmount = o.DiscountAmount,
                    ShippingFee = o.ShippingFee,
                    TotalPayAmount = o.TotalPayAmount
                });

            return await PagedResult<AdminOrderDto>.CreateAsync(items, request.PageNumber, request.PageSize);
        }

        public async Task<AdminOrderSummaryDto> GetOrderSummaryAsync()
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);
            var currentPeriodStart = today.AddDays(-29);
            var previousPeriodStart = today.AddDays(-59);

            var totalOrders = await _context.Orders.CountAsync();
            var todayOrders = await _context.Orders.CountAsync(o => o.OrderDate >= today && o.OrderDate < tomorrow);
            var pendingOrders = await _context.Orders.CountAsync(o => o.OrderStatus == OrderStatusEnum.Pending);
            var processingOrders = await _context.Orders.CountAsync(o => o.OrderStatus == OrderStatusEnum.Processing);
            var shippedOrders = await _context.Orders.CountAsync(o => o.OrderStatus == OrderStatusEnum.Shipped);
            var deliveredOrders = await _context.Orders.CountAsync(o => o.OrderStatus == OrderStatusEnum.Delivered);
            var cancelledOrders = await _context.Orders.CountAsync(o => o.OrderStatus == OrderStatusEnum.Cancelled);

            var totalRevenue = await _context.Orders
                .Where(o => o.OrderStatus != OrderStatusEnum.Cancelled)
                .SumAsync(o => o.TotalPayAmount);

            var todayRevenue = await _context.Orders
                .Where(o => o.OrderDate >= today
                         && o.OrderDate < tomorrow
                         && o.OrderStatus != OrderStatusEnum.Cancelled)
                .SumAsync(o => o.TotalPayAmount);

            var currentPeriodOrders = await _context.Orders
                .CountAsync(o => o.OrderDate >= currentPeriodStart && o.OrderDate < tomorrow);

            var previousPeriodOrders = await _context.Orders
                .CountAsync(o => o.OrderDate >= previousPeriodStart && o.OrderDate < currentPeriodStart);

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

            return new AdminOrderSummaryDto
            {
                TotalOrders = totalOrders,
                TodayOrders = todayOrders,
                PendingOrders = pendingOrders,
                ProcessingOrders = processingOrders,
                ShippedOrders = shippedOrders,
                DeliveredOrders = deliveredOrders,
                CancelledOrders = cancelledOrders,
                TotalRevenue = totalRevenue,
                TodayRevenue = todayRevenue,
                OrdersGrowthPercent = AdminDashboardService.CalculateGrowthPercent(currentPeriodOrders, previousPeriodOrders),
                RevenueGrowthPercent = AdminDashboardService.CalculateGrowthPercent(currentPeriodRevenue, previousPeriodRevenue)
            };
        }

        public async Task<byte[]> ExportOrdersCsvAsync(GetAdminOrdersRequest request)
        {
            var orders = await BuildFilteredOrdersQuery(request)
                .AsNoTracking()
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Mã đơn hàng,Ngày đặt,Khách hàng,Email,Người nhận,SĐT nhận,Địa chỉ giao hàng,Trạng thái đơn,Phương thức thanh toán,Trạng thái thanh toán,Tổng tiền hàng,Giảm giá,Phí vận chuyển,Thành tiền,Tổng giá nhập");

            foreach (var o in orders)
            {
                sb.AppendLine(string.Join(",",
                    EscapeCsv(o.OrderCode),
                    o.OrderDate.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                    EscapeCsv(o.Customer?.FullName ?? string.Empty),
                    EscapeCsv(o.Customer?.Email ?? string.Empty),
                    EscapeCsv(o.ReceiverName),
                    EscapeCsv(o.ReceiverPhone),
                    EscapeCsv(o.ShippingAddress),
                    EscapeCsv(o.OrderStatus.Name),
                    EscapeCsv(o.PaymentMethod.Name),
                    EscapeCsv(o.PaymentStatus.Name),
                    o.TotalOriginalAmount.ToString("0.##", CultureInfo.InvariantCulture),
                    o.DiscountAmount.ToString("0.##", CultureInfo.InvariantCulture),
                    o.ShippingFee.ToString("0.##", CultureInfo.InvariantCulture),
                    o.TotalPayAmount.ToString("0.##", CultureInfo.InvariantCulture),
                    o.TotalImportPrice.ToString("0.##", CultureInfo.InvariantCulture)));
            }

            return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        }

        public async Task<AdminOrderDetailDto?> GetOrderByIdAsync(int orderId)
        {
            var order = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order == null)
            {
                return null;
            }

            return new AdminOrderDetailDto
            {
                OrderId = order.OrderId,
                OrderCode = order.OrderCode,
                CustomerId = order.CustomerId,
                CustomerName = order.Customer.FullName,
                CustomerEmail = order.Customer.Email,
                OrderDate = order.OrderDate,
                OrderStatus = order.OrderStatus.Name,
                PaymentMethod = order.PaymentMethod.Name,
                PaymentStatus = order.PaymentStatus.Name,
                TotalOriginalAmount = order.TotalOriginalAmount,
                TotalImportPrice = order.TotalImportPrice,
                DiscountAmount = order.DiscountAmount,
                ShippingFee = order.ShippingFee,
                TotalPayAmount = order.TotalPayAmount,
                ReceiverName = order.ReceiverName,
                ReceiverPhone = order.ReceiverPhone,
                ShippingAddress = order.ShippingAddress,
                Note = order.Note,
                Items = order.OrderItems.Select(oi => new AdminOrderItemDto
                {
                    OrderItemId = oi.OrderItemId,
                    ProductId = oi.ProductId,
                    ProductName = oi.ProductName,
                    Price = oi.Price,
                    ImportPrice = oi.ImportPrice,
                    Quantity = oi.Quantity,
                    Amount = oi.Amount
                }).ToList()
            };
        }

        public async Task<AdminOrderDetailDto?> UpdateOrderAsync(int orderId, UpdateAdminOrderRequest request)
        {
            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();

                try
                {
                    var order = await _context.Orders
                        .Include(o => o.OrderItems)
                        .FirstOrDefaultAsync(o => o.OrderId == orderId);

                    if (order == null)
                    {
                        return null;
                    }

                    if (order.OrderStatus != OrderStatusEnum.Pending && order.OrderStatus != OrderStatusEnum.Processing)
                    {
                        throw new InvalidOperationException($"Không thể chỉnh sửa đơn hàng ở trạng thái '{order.OrderStatus.Name}'.");
                    }

                    order.ReceiverName = request.ReceiverName.Trim();
                    order.ReceiverPhone = request.ReceiverPhone.Trim();
                    order.ShippingAddress = request.ShippingAddress.Trim();
                    order.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();

                    if (request.DiscountAmount.HasValue)
                    {
                        order.DiscountAmount = request.DiscountAmount.Value;
                    }

                    if (request.ShippingFee.HasValue)
                    {
                        order.ShippingFee = request.ShippingFee.Value;
                    }

                    if (request.Items != null)
                    {
                        if (request.Items.Count == 0)
                        {
                            throw new ArgumentException("Đơn hàng phải có ít nhất một sản phẩm.");
                        }

                        var requestedItems = request.Items
                            .GroupBy(i => i.ProductId)
                            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

                        var existingItemsByProduct = order.OrderItems
                            .ToDictionary(oi => oi.ProductId);

                        var affectedProductIds = existingItemsByProduct.Keys
                            .Union(requestedItems.Keys)
                            .ToList();

                        var products = await _context.Products
                            .Where(p => affectedProductIds.Contains(p.ProductId))
                            .ToDictionaryAsync(p => p.ProductId);

                        // Xóa các mặt hàng không còn trong đơn và hoàn lại tồn kho
                        var removedItems = order.OrderItems
                            .Where(oi => !requestedItems.ContainsKey(oi.ProductId))
                            .ToList();

                        foreach (var removed in removedItems)
                        {
                            if (products.TryGetValue(removed.ProductId, out var removedProduct))
                            {
                                removedProduct.StockQuantity += removed.Quantity;
                            }

                            order.OrderItems.Remove(removed);
                            _context.OrderItems.Remove(removed);
                        }

                        // Cập nhật số lượng các mặt hàng đã có (giữ nguyên Price & ImportPrice tại thời điểm tạo đơn)
                        // và thêm mới mặt hàng phát sinh (lấy Price & ImportPrice hiện tại của Product)
                        foreach (var (productId, newQuantity) in requestedItems)
                        {
                            if (existingItemsByProduct.TryGetValue(productId, out var existingItem))
                            {
                                var delta = newQuantity - existingItem.Quantity;
                                if (delta > 0)
                                {
                                    if (!products.TryGetValue(productId, out var product))
                                    {
                                        throw new ArgumentException($"Sản phẩm với ID {productId} không tồn tại.");
                                    }

                                    if (product.StockQuantity < delta)
                                    {
                                        throw new InvalidOperationException($"Sản phẩm {product.ProductName} không đủ tồn kho.");
                                    }

                                    product.StockQuantity -= delta;
                                }
                                else if (delta < 0 && products.TryGetValue(productId, out var product))
                                {
                                    product.StockQuantity += -delta;
                                }

                                existingItem.Quantity = newQuantity;
                                existingItem.Amount = existingItem.Price * newQuantity;
                            }
                            else
                            {
                                if (!products.TryGetValue(productId, out var product))
                                {
                                    throw new ArgumentException($"Sản phẩm với ID {productId} không tồn tại.");
                                }

                                if (!product.IsVisible)
                                {
                                    throw new InvalidOperationException($"Sản phẩm {product.ProductName} hiện không còn được bán.");
                                }

                                if (product.StockQuantity < newQuantity)
                                {
                                    throw new InvalidOperationException($"Sản phẩm {product.ProductName} không đủ tồn kho.");
                                }

                                product.StockQuantity -= newQuantity;

                                order.OrderItems.Add(new OrderItem
                                {
                                    OrderId = order.OrderId,
                                    ProductId = product.ProductId,
                                    ProductName = product.ProductName,
                                    Price = product.Price,
                                    ImportPrice = product.ImportPrice,
                                    Quantity = newQuantity,
                                    Amount = product.Price * newQuantity
                                });
                            }
                        }

                        order.TotalOriginalAmount = order.OrderItems.Sum(oi => oi.Amount);
                        order.TotalImportPrice = order.OrderItems.Sum(oi => oi.ImportPrice * oi.Quantity);
                    }

                    order.TotalPayAmount = Math.Max(0m, order.TotalOriginalAmount - order.DiscountAmount + order.ShippingFee);

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return await GetOrderByIdAsync(orderId);
                }
                catch (DbUpdateConcurrencyException)
                {
                    await transaction.RollbackAsync();
                    throw new InvalidOperationException("Tồn kho vừa thay đổi, vui lòng thử lại.");
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            });
        }

        public async Task<bool> UpdateOrderStatusAsync(int orderId, short orderStatusValue)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var order = await _context.Orders
                    .Include(o => o.OrderItems)
                    .FirstOrDefaultAsync(o => o.OrderId == orderId);

                if (order == null)
                {
                    return false;
                }

                var newStatus = OrderStatusEnum.FromValue(orderStatusValue);

                ValidateOrderStatusTransition(order.OrderStatus, newStatus);

                if (newStatus == OrderStatusEnum.Cancelled)
                {
                    await ReturnStockForCancelledOrderAsync(order);
                }

                order.OrderStatus = newStatus;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync();
                throw new InvalidOperationException("Tồn kho vừa thay đổi, vui lòng thử lại.");
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private async Task ReturnStockForCancelledOrderAsync(Order order)
        {
            if (order.IsStockReturned)
            {
                return;
            }

            foreach (var item in order.OrderItems)
            {
                var product = await _context.Products
                    .FirstOrDefaultAsync(p => p.ProductId == item.ProductId);

                if (product != null)
                {
                    product.StockQuantity += item.Quantity;
                }
            }

            order.IsStockReturned = true;
        }

        public async Task<bool> UpdatePaymentStatusAsync(int orderId, short paymentStatusValue)
        {
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order == null)
            {
                return false;
            }

            order.PaymentStatus = PaymentStatusEnum.FromValue(paymentStatusValue);

            await _context.SaveChangesAsync();
            return true;
        }

        private IQueryable<Order> BuildFilteredOrdersQuery(GetAdminOrdersRequest request)
        {
            var query = _context.Orders
                .Include(o => o.Customer)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var searchTerm = request.SearchTerm.Trim().ToLower();

                query = query.Where(o =>
                    o.OrderCode.ToLower().Contains(searchTerm)
                    || o.ReceiverName.ToLower().Contains(searchTerm)
                    || o.ReceiverPhone.ToLower().Contains(searchTerm)
                    || (o.Customer.FullName != null && o.Customer.FullName.ToLower().Contains(searchTerm))
                    || (o.Customer.Email != null && o.Customer.Email.ToLower().Contains(searchTerm)));
            }

            if (request.OrderStatusValue.HasValue)
            {
                var status = OrderStatusEnum.FromValue(request.OrderStatusValue.Value);
                query = query.Where(o => o.OrderStatus == status);
            }

            if (request.PaymentStatusValue.HasValue)
            {
                var status = PaymentStatusEnum.FromValue(request.PaymentStatusValue.Value);
                query = query.Where(o => o.PaymentStatus == status);
            }

            if (request.FromDate.HasValue)
            {
                var fromDate = request.FromDate.Value.Date;
                query = query.Where(o => o.OrderDate >= fromDate);
            }

            if (request.ToDate.HasValue)
            {
                var toDate = request.ToDate.Value.Date.AddDays(1);
                query = query.Where(o => o.OrderDate < toDate);
            }

            return query;
        }

        private static string EscapeCsv(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            {
                return $"\"{value.Replace("\"", "\"\"")}\"";
            }

            return value;
        }

        private static void ValidateOrderStatusTransition(OrderStatusEnum currentStatus, OrderStatusEnum newStatus)
        {
            if (currentStatus == newStatus)
            {
                return;
            }

            if (currentStatus == OrderStatusEnum.Delivered)
            {
                throw new InvalidOperationException("Đơn hàng đã giao thành công, không thể thay đổi trạng thái.");
            }

            if (currentStatus == OrderStatusEnum.Cancelled)
            {
                throw new InvalidOperationException("Đơn hàng đã hủy, không thể thay đổi trạng thái.");
            }

            var isValid = currentStatus.Value switch
            {
                1 => newStatus == OrderStatusEnum.Processing
                  || newStatus == OrderStatusEnum.Cancelled,

                2 => newStatus == OrderStatusEnum.Shipped
                  || newStatus == OrderStatusEnum.Cancelled,

                3 => newStatus == OrderStatusEnum.Delivered,

                _ => false
            };

            if (!isValid)
            {
                throw new InvalidOperationException(
                    $"Không thể chuyển trạng thái đơn hàng từ '{currentStatus.Name}' sang '{newStatus.Name}'.");
            }
        }
    }
}
