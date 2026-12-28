
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VNC.Application.Interfaces;
using VNC.Application.Models;
using VNC.Application.Models.Orders;
using VNC.Domain.Entities;
using VNC.Domain.Enumerations;

namespace VNC.Application.Services
{
    public class OrderService : IOrderService
    {
        private readonly IAppDbContext _context;
        private readonly AppSettings _appSettings;
        public OrderService(IAppDbContext context, IOptions<AppSettings> appSettings)
        {
            _context = context;
            _appSettings = appSettings.Value;
        }

        public async Task<string> GenerateOrderCodeAsync(string storeCode, string branchCode)
        {
            var today = DateTime.Today; // Lấy ngày hiện tại (chỉ giữ phần ngày, giờ là 00:00:00)
            int nextValue = 1;

            // Sử dụng Database Transaction để đảm bảo an toàn dữ liệu khi có nhiều request đồng thời
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Tìm dòng số thứ tự của cửa hàng + chi nhánh trong ngày hôm nay
                var sequence = await _context.OrderSequences
                    .FirstOrDefaultAsync(os => os.StoreCode == storeCode
                                            && os.BranchCode == branchCode
                                            && os.OrderDate == today);

                if (sequence == null)
                {
                    // Nếu chưa có (đơn hàng đầu tiên của ngày mới), tiến hành khởi tạo dòng mới với giá trị khởi điểm = 1
                    sequence = new OrderSequence
                    {
                        StoreCode = storeCode,
                        BranchCode = branchCode,
                        OrderDate = today,
                        CurrentValue = 1
                    };
                    _context.OrderSequences.Add(sequence);
                }
                else
                {
                    // Nếu đã có, tăng số thứ tự lên 1
                    sequence.CurrentValue += 1;
                    nextValue = sequence.CurrentValue;
                }

                // Lưu thay đổi xuống Database
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }

            // Định dạng chuỗi số thứ tự thành 4 chữ số (ví dụ: 1 -> "0001", 12 -> "0012")
            string sequenceStr = nextValue.ToString("D4");

            // Định dạng chuỗi ngày tháng YYYYMMDD (ví dụ: 20260604)
            string dateStr = today.ToString("yyyyMMdd");

            // Trả về mã hoàn chỉnh theo đúng cấu trúc: VNC-CS1-20260604-0001
            return $"{storeCode}-{branchCode}-{dateStr}-{sequenceStr}";
        }
        public async Task<string> CreateOrderAsync(CreateOrderDto dto, int customerId)
        {
            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();

                try
                {
                    string orderCode = await GenerateOrderCodeInternalAsync("VNC", "CS1");

                    decimal totalOriginalAmount = 0;
                    decimal totalImportPrice = 0;
                    var orderItems = new List<OrderItem>();

                    //foreach (var item in dto.Items)
                    //{
                    //    var product = await _context.Products.FindAsync(item.ProductId);
                    //    if (product == null)
                    //        throw new Exception($"Sản phẩm với ID {item.ProductId} không tồn tại.");

                    //    if (product.StockQuantity < item.Quantity)
                    //        throw new Exception($"Sản phẩm {product.ProductName} không đủ tồn kho.");

                    //    product.StockQuantity -= item.Quantity;

                    //    var amount = product.Price * item.Quantity;
                    //    totalOriginalAmount += amount;

                    //    orderItems.Add(new OrderItem
                    //    {
                    //        ProductId = product.ProductId,
                    //        ProductName = product.ProductName,
                    //        Price = product.Price,
                    //        Quantity = item.Quantity,
                    //        Amount = amount
                    //    });
                    //}
                    var requestedItems = dto.Items
                        .GroupBy(i => i.ProductId)
                        .Select(g => new
                        {
                            ProductId = g.Key,
                            Quantity = g.Sum(x => x.Quantity)
                        })
                        .ToList();
                    foreach (var item in requestedItems)
                    {
                        var product = await _context.Products.FindAsync(item.ProductId);

                        if (product == null)
                        {
                            throw new Exception($"Sản phẩm với ID {item.ProductId} không tồn tại.");
                        }

                        if (!product.IsVisible)
                        {
                            throw new InvalidOperationException($"Sản phẩm {product.ProductName} hiện không còn được bán.");
                        }

                        if (product.StockQuantity < item.Quantity)
                        {
                            throw new Exception($"Sản phẩm {product.ProductName} không đủ tồn kho.");
                        }

                        product.StockQuantity -= item.Quantity;

                        var amount = product.Price * item.Quantity;
                        var importPrice = product.ImportPrice;
                        totalOriginalAmount += amount;
                        totalImportPrice += importPrice * item.Quantity;

                        orderItems.Add(new OrderItem
                        {
                            ProductId = product.ProductId,
                            ProductName = product.ProductName,
                            Price = product.Price,
                            ImportPrice = importPrice,
                            Quantity = item.Quantity,
                            Amount = amount
                        });
                    }

                    var order = new Order
                    {
                        OrderCode = orderCode,
                        CustomerId = customerId,
                        OrderStatus = OrderStatusEnum.Processing,
                        PaymentMethod = PaymentMethodEnum.FromName(dto.PaymentMethod),
                        PaymentStatus = PaymentStatusEnum.Unpaid,
                        ReceiverName = dto.ReceiverName,
                        ReceiverPhone = dto.ReceiverPhone,
                        ShippingAddress = dto.ShippingAddress,
                        TotalOriginalAmount = totalOriginalAmount,
                        TotalImportPrice = totalImportPrice,
                        TotalPayAmount = totalOriginalAmount,
                        Note = dto.Note,
                        OrderItems = orderItems
                    };

                    // 4. Lưu vào Database
                    _context.Orders.Add(order);

                    var productIdsInOrder = requestedItems.Select(i => i.ProductId).ToList();//dto.Items.Select(i => i.ProductId).ToList();
                    var cartItemsToRemove = await _context.CartItems
                        .Where(ci => ci.Cart.CustomerId == customerId && productIdsInOrder.Contains(ci.ProductId))
                        .ToListAsync();

                    if (cartItemsToRemove.Any())
                    {
                        _context.CartItems.RemoveRange(cartItemsToRemove);
                    }

                    // 6. Lưu tất cả thay đổi xuống Database (Trừ kho, Thêm đơn, Xóa giỏ)
                    await _context.SaveChangesAsync();

                    await transaction.CommitAsync();

                    return orderCode;
                }
                catch (DbUpdateConcurrencyException)
                {
                    await transaction.RollbackAsync();
                    throw new InvalidOperationException("Tồn kho vừa thay đổi, vui lòng kiểm tra giỏ hàng và thử lại.");
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            });
        }
        private async Task<string> GenerateOrderCodeInternalAsync(string storeCode, string branchCode)
        {
            var today = DateTime.Today;
            int nextValue = 1;

            var sequence = await _context.OrderSequences
                .FirstOrDefaultAsync(os => os.StoreCode == storeCode
                                        && os.BranchCode == branchCode
                                        && os.OrderDate == today);

            if (sequence == null)
            {
                sequence = new OrderSequence
                {
                    StoreCode = storeCode,
                    BranchCode = branchCode,
                    OrderDate = today,
                    CurrentValue = 1
                };

                _context.OrderSequences.Add(sequence);
            }
            else
            {
                sequence.CurrentValue += 1;
                nextValue = sequence.CurrentValue;
            }

            string sequenceStr = nextValue.ToString("D4");
            string dateStr = today.ToString("yyyyMMdd");

            return $"{storeCode}-{branchCode}-{dateStr}-{sequenceStr}";
        }
        public async Task<QrPaymentResultDto> GenerateOrderQrPaymentAsync(string orderCode, int customerId)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.OrderCode == orderCode && o.CustomerId == customerId);

            if (order == null)
                throw new KeyNotFoundException($"Không tìm thấy đơn hàng với mã {orderCode}.");

            // 1. Chuẩn bị các tham số cần thiết
            string bankBin = _appSettings.VietQRSettings.BankBin;
            string accountNumber = _appSettings.VietQRSettings.AccountNumber;
            string template = _appSettings.VietQRSettings.Template;
            string accountName = Uri.EscapeDataString(_appSettings.VietQRSettings.AccountName);

            int amount = (int)order.TotalPayAmount;
            string description = Uri.EscapeDataString($"THANH TOAN DON HANG {orderCode}");

            // 2. Định dạng chuỗi URL động bằng string.Format cực kỳ sạch sẽ!
            string qrCodeUrl = string.Format(
                _appSettings.VietQRSettings.QrUrlTemplate,
                bankBin,        // {0}
                accountNumber,  // {1}
                template,       // {2}
                amount,         // {3}
                description,    // {4}
                accountName     // {5}
            );

            return new QrPaymentResultDto
            {
                QrCodeUrl = qrCodeUrl,
                QrDataString = qrCodeUrl,
                OrderCode = orderCode,
                TotalAmount = order.TotalPayAmount
            };
        }

        public async Task<PagedResult<CustomerOrderDto>> GetCustomerOrdersAsync(int customerId, GetCustomerOrdersRequest request)
        {
            request.PageNumber = Math.Max(1, request.PageNumber);
            request.PageSize = Math.Clamp(request.PageSize, 1, 100);

            var query = _context.Orders
                .AsNoTracking()
                .Where(o => o.CustomerId == customerId);

            if (request.OrderStatusValue.HasValue)
            {
                var status = OrderStatusEnum.FromValue(request.OrderStatusValue.Value);
                query = query.Where(o => o.OrderStatus == status);
            }

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.Trim().ToLower();
                query = query.Where(o => o.OrderCode.ToLower().Contains(term));
            }

            var totalCount = await query.CountAsync();

            var rawItems = await query
                .OrderByDescending(o => o.OrderDate)
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(o => new
                {
                    o.OrderId,
                    o.OrderCode,
                    o.OrderDate,
                    o.OrderStatus,
                    o.PaymentMethod,
                    o.PaymentStatus,
                    TotalItems = o.OrderItems.Sum(oi => oi.Quantity),
                    o.TotalOriginalAmount,
                    o.DiscountAmount,
                    o.ShippingFee,
                    o.TotalPayAmount
                })
                .ToListAsync();

            var items = rawItems.Select(o => new CustomerOrderDto
            {
                OrderId = o.OrderId,
                OrderCode = o.OrderCode,
                OrderDate = o.OrderDate,
                OrderStatusValue = o.OrderStatus.Value,
                OrderStatus = o.OrderStatus.Name,
                PaymentMethod = o.PaymentMethod.Name,
                PaymentStatus = o.PaymentStatus.Name,
                TotalItems = o.TotalItems,
                TotalOriginalAmount = o.TotalOriginalAmount,
                DiscountAmount = o.DiscountAmount,
                ShippingFee = o.ShippingFee,
                TotalPayAmount = o.TotalPayAmount,
                CanCancel = o.OrderStatus == OrderStatusEnum.Pending || o.OrderStatus == OrderStatusEnum.Processing
            }).ToList();

            return new PagedResult<CustomerOrderDto>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize
            };
        }

        public async Task<CustomerOrderDetailDto?> GetCustomerOrderByCodeAsync(int customerId, string orderCode)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.OrderCode == orderCode && o.CustomerId == customerId);

            if (order == null)
            {
                return null;
            }

            return new CustomerOrderDetailDto
            {
                OrderId = order.OrderId,
                OrderCode = order.OrderCode,
                OrderDate = order.OrderDate,
                OrderStatusValue = order.OrderStatus.Value,
                OrderStatus = order.OrderStatus.Name,
                PaymentMethod = order.PaymentMethod.Name,
                PaymentStatus = order.PaymentStatus.Name,
                TotalItems = order.OrderItems.Sum(oi => oi.Quantity),
                TotalOriginalAmount = order.TotalOriginalAmount,
                DiscountAmount = order.DiscountAmount,
                ShippingFee = order.ShippingFee,
                TotalPayAmount = order.TotalPayAmount,
                CanCancel = order.OrderStatus == OrderStatusEnum.Pending || order.OrderStatus == OrderStatusEnum.Processing,
                ReceiverName = order.ReceiverName,
                ReceiverPhone = order.ReceiverPhone,
                ShippingAddress = order.ShippingAddress,
                Note = order.Note,
                Items = order.OrderItems.Select(oi => new CustomerOrderItemDto
                {
                    OrderItemId = oi.OrderItemId,
                    ProductId = oi.ProductId,
                    ProductName = oi.ProductName,
                    ThumbnailUrl = oi.Product?.ThumbnailUrl,
                    Unit = oi.Product?.Unit,
                    Price = oi.Price,
                    Quantity = oi.Quantity,
                    Amount = oi.Amount
                }).ToList()
            };
        }

        public async Task<bool> CancelOrderAsync(int customerId, string orderCode)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var order = await _context.Orders
                    .Include(o => o.OrderItems)
                    .FirstOrDefaultAsync(o => o.OrderCode == orderCode && o.CustomerId == customerId);

                if (order == null)
                {
                    return false;
                }

                if (order.OrderStatus != OrderStatusEnum.Pending && order.OrderStatus != OrderStatusEnum.Processing)
                {
                    throw new InvalidOperationException($"Không thể hủy đơn hàng ở trạng thái '{order.OrderStatus.Name}'.");
                }

                if (!order.IsStockReturned)
                {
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

                order.OrderStatus = OrderStatusEnum.Cancelled;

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
    }
}
