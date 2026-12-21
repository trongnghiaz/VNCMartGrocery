using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using VNC.Application.Interfaces;
using VNC.Application.Models;
using VNC.Application.Models.Orders;
using VNC.Application.Services;

namespace VNC.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class OrderController : ControllerBase
    {
        private readonly IOrderService _orderService;
        private readonly IUserContextService _userContextService;
        public OrderController(IOrderService orderService, IUserContextService userContextService)
        {
            _orderService = orderService;
            _userContextService = userContextService;
        }

        [HttpGet]
        [HttpGet("my-orders")]
        public async Task<IActionResult> GetMyOrders([FromQuery] GetCustomerOrdersRequest request)
        {
            int? customerId = _userContextService.GetUserId();
            if (!customerId.HasValue)
            {
                return Unauthorized(ApiResponse<object>.Failure("Không thể xác định danh tính tài khoản người dùng.", StatusCodes.Status401Unauthorized));
            }

            var result = await _orderService.GetCustomerOrdersAsync(customerId.Value, request);
            return Ok(ApiResponse<PagedResult<CustomerOrderDto>>.Success(result));
        }

        [HttpGet("{orderCode}")]
        public async Task<IActionResult> GetOrderByCode(string orderCode)
        {
            int? customerId = _userContextService.GetUserId();
            if (!customerId.HasValue)
            {
                return Unauthorized(ApiResponse<object>.Failure("Không thể xác định danh tính tài khoản người dùng.", StatusCodes.Status401Unauthorized));
            }

            var result = await _orderService.GetCustomerOrderByCodeAsync(customerId.Value, orderCode);
            if (result == null)
            {
                return NotFound(ApiResponse<CustomerOrderDetailDto>.Failure("Không tìm thấy đơn hàng.", StatusCodes.Status404NotFound));
            }

            return Ok(ApiResponse<CustomerOrderDetailDto>.Success(result));
        }

        [HttpPost("checkout")]
        public async Task<IActionResult> Checkout([FromBody] CreateOrderDto request)
        {
            int? customerId = _userContextService.GetUserId();
            if (!customerId.HasValue)
            {
                return Unauthorized(ApiResponse<object>.Failure("Không thể xác định danh tính tài khoản người dùng.", StatusCodes.Status401Unauthorized));
            }

            string resultOrderCode = await _orderService.CreateOrderAsync(request, customerId.Value);

            return Ok(ApiResponse<string>.Success(resultOrderCode));
        }

        [HttpPut("{orderCode}/cancel")]
        public async Task<IActionResult> CancelOrder(string orderCode)
        {
            int? customerId = _userContextService.GetUserId();
            if (!customerId.HasValue)
            {
                return Unauthorized(ApiResponse<object>.Failure("Không thể xác định danh tính tài khoản người dùng.", StatusCodes.Status401Unauthorized));
            }

            var success = await _orderService.CancelOrderAsync(customerId.Value, orderCode);
            if (!success)
            {
                return NotFound(ApiResponse<bool>.Failure("Không tìm thấy đơn hàng.", StatusCodes.Status404NotFound));
            }

            return Ok(ApiResponse<bool>.Success(true));
        }

        [HttpGet("{orderCode}/qr-payment")]
        public async Task<IActionResult> GetQrPayment(string orderCode)
        {
            int? customerId = _userContextService.GetUserId();
            if (!customerId.HasValue)
            {
                return Unauthorized(ApiResponse<object>.Failure("Không thể xác định danh tính tài khoản người dùng.", StatusCodes.Status401Unauthorized));
            }

            var result = await _orderService.GenerateOrderQrPaymentAsync(orderCode, customerId.Value);
            return Ok(ApiResponse<QrPaymentResultDto>.Success(result));
        }
    }
}
