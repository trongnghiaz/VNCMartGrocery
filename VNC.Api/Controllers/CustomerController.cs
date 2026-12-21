using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VNC.Application.Interfaces;
using VNC.Application.Models;
using VNC.Application.Models.Customers;

namespace VNC.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CustomerController : ControllerBase
    {
        private readonly ICustomerService _customerService;
        private readonly IUserContextService _userContextService;

        public CustomerController(ICustomerService customerService, IUserContextService userContextService)
        {
            _customerService = customerService;
            _userContextService = userContextService;
        }

        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            int? customerId = _userContextService.GetUserId();
            if (!customerId.HasValue)
            {
                return Unauthorized(ApiResponse<object>.Failure("Không thể xác định danh tính khách hàng.", StatusCodes.Status401Unauthorized));
            }

            var result = await _customerService.GetProfileAsync(customerId.Value);
            if (result == null)
            {
                return NotFound(ApiResponse<CustomerProfileDto>.Failure("Không tìm thấy tài khoản khách hàng.", StatusCodes.Status404NotFound));
            }

            return Ok(ApiResponse<CustomerProfileDto>.Success(result));
        }

        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateCustomerProfileRequest request)
        {
            int? customerId = _userContextService.GetUserId();
            if (!customerId.HasValue)
            {
                return Unauthorized(ApiResponse<object>.Failure("Không thể xác định danh tính khách hàng.", StatusCodes.Status401Unauthorized));
            }

            var result = await _customerService.UpdateProfileAsync(customerId.Value, request);
            if (result == null)
            {
                return NotFound(ApiResponse<CustomerProfileDto>.Failure("Không tìm thấy tài khoản khách hàng.", StatusCodes.Status404NotFound));
            }

            return Ok(ApiResponse<CustomerProfileDto>.Success(result));
        }

        [HttpGet("addresses")]
        public async Task<IActionResult> GetAddresses()
        {
            int? customerId = _userContextService.GetUserId();
            if (!customerId.HasValue)
            {
                return Unauthorized(ApiResponse<object>.Failure("Không thể xác định danh tính khách hàng.", StatusCodes.Status401Unauthorized));
            }

            var result = await _customerService.GetAddressesAsync(customerId.Value);
            return Ok(ApiResponse<List<CustomerAddressDto>>.Success(result));
        }

        [HttpPost("addresses")]
        public async Task<IActionResult> CreateAddress([FromBody] SaveCustomerAddressRequest request)
        {
            int? customerId = _userContextService.GetUserId();
            if (!customerId.HasValue)
            {
                return Unauthorized(ApiResponse<object>.Failure("Không thể xác định danh tính khách hàng.", StatusCodes.Status401Unauthorized));
            }

            var result = await _customerService.CreateAddressAsync(customerId.Value, request);
            return StatusCode(StatusCodes.Status201Created, ApiResponse<CustomerAddressDto>.Success(result, StatusCodes.Status201Created));
        }

        [HttpPut("addresses/{addressId}")]
        public async Task<IActionResult> UpdateAddress(int addressId, [FromBody] SaveCustomerAddressRequest request)
        {
            int? customerId = _userContextService.GetUserId();
            if (!customerId.HasValue)
            {
                return Unauthorized(ApiResponse<object>.Failure("Không thể xác định danh tính khách hàng.", StatusCodes.Status401Unauthorized));
            }

            var result = await _customerService.UpdateAddressAsync(customerId.Value, addressId, request);
            if (result == null)
            {
                return NotFound(ApiResponse<CustomerAddressDto>.Failure("Không tìm thấy địa chỉ giao hàng.", StatusCodes.Status404NotFound));
            }

            return Ok(ApiResponse<CustomerAddressDto>.Success(result));
        }

        [HttpDelete("addresses/{addressId}")]
        public async Task<IActionResult> DeleteAddress(int addressId)
        {
            int? customerId = _userContextService.GetUserId();
            if (!customerId.HasValue)
            {
                return Unauthorized(ApiResponse<object>.Failure("Không thể xác định danh tính khách hàng.", StatusCodes.Status401Unauthorized));
            }

            var success = await _customerService.DeleteAddressAsync(customerId.Value, addressId);
            if (!success)
            {
                return NotFound(ApiResponse<bool>.Failure("Không tìm thấy địa chỉ giao hàng.", StatusCodes.Status404NotFound));
            }

            return Ok(ApiResponse<bool>.Success(true));
        }

        [HttpPut("addresses/{addressId}/default")]
        public async Task<IActionResult> SetDefaultAddress(int addressId)
        {
            int? customerId = _userContextService.GetUserId();
            if (!customerId.HasValue)
            {
                return Unauthorized(ApiResponse<object>.Failure("Không thể xác định danh tính khách hàng.", StatusCodes.Status401Unauthorized));
            }

            var result = await _customerService.SetDefaultAddressAsync(customerId.Value, addressId);
            if (result == null)
            {
                return NotFound(ApiResponse<CustomerAddressDto>.Failure("Không tìm thấy địa chỉ giao hàng.", StatusCodes.Status404NotFound));
            }

            return Ok(ApiResponse<CustomerAddressDto>.Success(result));
        }
    }
}
