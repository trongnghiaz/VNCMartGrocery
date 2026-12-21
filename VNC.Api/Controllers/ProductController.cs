using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VNC.Application.Interfaces;
using VNC.Application.Models;
using VNC.Application.Models.Products;

namespace VNC.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductController : ControllerBase
    {
        private readonly IProductService _productService;
        private readonly IUserContextService _userContextService;

        public ProductController(IProductService productService, IUserContextService userContextService)
        {
            _productService = productService;
            _userContextService = userContextService;
        }

        [HttpGet]
        public async Task<IActionResult> GetProducts([FromQuery] GetPublicProductsRequest request)
        {
            var result = await _productService.GetProductsAsync(request);
            return Ok(ApiResponse<PagedResult<ProductDto>>.Success(result));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _productService.GetProductByIdAsync(id);
            if (result == null)
                return NotFound(ApiResponse<ProductDetailDto>.Failure("Không tìm thấy sản phẩm.", StatusCodes.Status404NotFound));

            return Ok(ApiResponse<ProductDetailDto>.Success(result));
        }

        [HttpGet("{id}/reviews")]
        public async Task<IActionResult> GetReviews(int id, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10)
        {
            var result = await _productService.GetProductReviewsAsync(id, pageNumber, pageSize);
            return Ok(ApiResponse<PagedResult<ProductReviewDto>>.Success(result));
        }

        [HttpPost("{id}/reviews")]
        [Authorize]
        public async Task<IActionResult> CreateReview(int id, [FromBody] CreateProductReviewRequest request)
        {
            int? customerId = _userContextService.GetUserId();
            if (!customerId.HasValue)
            {
                return Unauthorized(ApiResponse<object>.Failure("Không thể xác định danh tính khách hàng.", StatusCodes.Status401Unauthorized));
            }

            var result = await _productService.CreateProductReviewAsync(id, customerId.Value, request);
            return StatusCode(StatusCodes.Status201Created, ApiResponse<ProductReviewDto>.Success(result, StatusCodes.Status201Created));
        }

        //[HttpPost]
        //[Authorize(Roles = "Admin,Manager")]
        //public async Task<IActionResult> Create([FromBody] CreateProductRequest request)
        //{
        //    var result = await _productService.CreateProductAsync(request);
        //    return CreatedAtAction(nameof(GetById), new { id = result.ProductId }, ApiResponse<ProductDetailDto>.Success(result, 21));
        //}

        //[HttpPut("{id}")]
        //[Authorize(Roles = "Admin,Manager,Staff")]
        //public async Task<IActionResult> Update(int id, [FromBody] UpdateProductRequest request)
        //{
        //    var success = await _productService.UpdateProductAsync(id, request);
        //    if (!success)
        //        return NotFound(ApiResponse<bool>.Failure("Không tìm thấy sản phẩm để cập nhật."));

        //    return Ok(ApiResponse<bool>.Success(true));
        //}

        //[HttpDelete("{id}")]
        //[Authorize(Roles = "Admin,Manager")]
        //public async Task<IActionResult> Delete(int id)
        //{
        //    var success = await _productService.DeleteProductAsync(id);
        //    if (!success)
        //        return NotFound(ApiResponse<bool>.Failure("Không tìm thấy sản phẩm để xóa."));

        //    return Ok(ApiResponse<bool>.Success(true));
        //}
    }
}
