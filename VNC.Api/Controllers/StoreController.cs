using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using VNC.Application.Models;

namespace VNC.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class StoreController : ControllerBase
    {
        private readonly StoreInfoSettings _storeInfo;

        public StoreController(IOptions<AppSettings> appSettings)
        {
            _storeInfo = appSettings.Value.StoreInfoSettings;
        }

        [HttpGet("info")]
        [AllowAnonymous]
        public IActionResult GetStoreInfo()
        {
            return Ok(ApiResponse<StoreInfoSettings>.Success(_storeInfo));
        }
    }
}
