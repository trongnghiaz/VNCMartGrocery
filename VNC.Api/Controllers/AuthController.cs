using Microsoft.AspNetCore.Mvc;
using VNC.Application.Interfaces;
using VNC.Application.Models;
using VNC.Application.Models.Auth;

namespace VNC.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("customer/register")]
        public async Task<IActionResult> RegisterCustomer([FromBody] RegisterRequest request)
        {
            try
            {
                var success = await _authService.RegisterCustomerAsync(request);
                return Ok(ApiResponse<bool>.Success(success));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<bool>.Failure(ex.Message));
            }
        }

        [HttpPost("customer/login")]
        public async Task<IActionResult> CustomerLogin([FromBody] LoginRequest request)
        {
            var result = await _authService.LoginCustomerAsync(request);
            if (result == null)
            {
                return Unauthorized(ApiResponse<AuthResultDto>.Failure("Số điện thoại hoặc mật khẩu không chính xác.", StatusCodes.Status401Unauthorized));
            }
            return Ok(ApiResponse<AuthResultDto>.Success(result));
        }

        [HttpPost("staff/login")]
        public async Task<IActionResult> StaffLogin([FromBody] LoginRequest request)
        {
            var result = await _authService.LoginStaffAsync(request);
            if (result == null)
            {
                return Unauthorized(ApiResponse<AuthResultDto>.Failure("Email hoặc mật khẩu không chính xác.", StatusCodes.Status401Unauthorized));
            }
            return Ok(ApiResponse<AuthResultDto>.Success(result));
        }

        [HttpPost("otp")]
        public async Task<IActionResult> GetOTP([FromBody] RequestOtpRequest request)
        {
            var result = await _authService.RequestLoginOtpAsync(request);
            if (result == null)
            {
                return NotFound(ApiResponse<OtpResponseDto>.Failure("Không tìm thấy tài khoản khách hàng hoạt động với số điện thoại này.", StatusCodes.Status404NotFound));
            }
            return Ok(ApiResponse<OtpResponseDto>.Success(result));
        }

        [HttpPost("otp/verify")]
        public async Task<IActionResult> VerifyOTP([FromBody] VerifyOtpRequest request)
        {
            var result = await _authService.VerifyLoginOtpAsync(request);
            if (result == null)
            {
                return Unauthorized(ApiResponse<AuthResultDto>.Failure("Mã OTP không hợp lệ hoặc đã hết hạn.", StatusCodes.Status401Unauthorized));
            }
            return Ok(ApiResponse<AuthResultDto>.Success(result));
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
        {
            var result = await _authService.ForgotPasswordAsync(request);
            if (result == null)
            {
                return NotFound(ApiResponse<OtpResponseDto>.Failure("Không tìm thấy tài khoản khách hàng hoạt động với số điện thoại này.", StatusCodes.Status404NotFound));
            }
            return Ok(ApiResponse<OtpResponseDto>.Success(result));
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            var success = await _authService.ResetPasswordAsync(request);
            if (!success)
            {
                return NotFound(ApiResponse<bool>.Failure("Không tìm thấy tài khoản khách hàng hoạt động với số điện thoại này.", StatusCodes.Status404NotFound));
            }
            return Ok(ApiResponse<bool>.Success(true));
        }
    }
}
