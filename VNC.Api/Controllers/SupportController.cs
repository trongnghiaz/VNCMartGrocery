using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VNC.Application.Interfaces;
using VNC.Application.Models;
using VNC.Application.Models.Admin.Support;

namespace VNC.Api.Controllers
{
    [ApiController]
    [Route("api/support")]
    public class SupportController : ControllerBase
    {
        private readonly ISupportService _supportService;
        private readonly IUserContextService _userContextService;

        public SupportController(ISupportService supportService, IUserContextService userContextService)
        {
            _supportService = supportService;
            _userContextService = userContextService;
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Create([FromBody] CreateSupportTicketRequest request)
        {
            var role = _userContextService.GetUserRole();
            int? customerId = string.Equals(role, "Customer", StringComparison.OrdinalIgnoreCase)
                ? _userContextService.GetUserId()
                : null;

            var result = await _supportService.CreateTicketAsync(request, customerId);
            return StatusCode(StatusCodes.Status201Created, ApiResponse<SupportTicketDetailDto>.Success(result, StatusCodes.Status201Created));
        }
    }
}
