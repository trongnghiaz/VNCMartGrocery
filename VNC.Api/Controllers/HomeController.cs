using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VNC.Application.Interfaces;
using VNC.Application.Models;
using VNC.Application.Models.Homes;

namespace VNC.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class HomeController : ControllerBase
    {
        private readonly IHomeService _homeService;

        public HomeController(IHomeService homeService)
        {
            _homeService = homeService;
        }
        [HttpGet("category-products")]
        public async Task<IActionResult> GetCategoryProducts()
        {
            var categoryProducts = await _homeService.GetCategoryProductsAsync();
            return Ok(ApiResponse<List<CategoryProductDto>>.Success(categoryProducts));
        }
    }
}
