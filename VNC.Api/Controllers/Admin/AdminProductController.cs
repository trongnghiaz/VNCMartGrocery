using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VNC.Application.Interfaces;
using VNC.Application.Models;
using VNC.Application.Models.Products;

namespace VNC.Api.Controllers.Admin
{
    [ApiController]
    [Route("api/admin/products")]
    [Authorize(Roles = "Admin")]
    public class AdminProductController : ControllerBase
    {
        private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        private const long MaxImageSizeBytes = 5 * 1024 * 1024;

        private readonly IProductService _productService;
        private readonly IWebHostEnvironment _environment;

        public AdminProductController(IProductService productService, IWebHostEnvironment environment)
        {
            _productService = productService;
            _environment = environment;
        }

        [HttpGet]
        public async Task<IActionResult> GetProducts([FromQuery] GetProductsRequest request)
        {
            var result = await _productService.GetAdminProductsAsync(request);
            return Ok(ApiResponse<PagedResult<ProductDto>>.Success(result));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _productService.GetAdminProductByIdAsync(id);

            if (result == null)
            {
                return NotFound(ApiResponse<ProductDetailDto>.Failure("Không tìm thấy sản phẩm."));
            }

            return Ok(ApiResponse<ProductDetailDto>.Success(result));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateProductRequest request)
        {
            var result = await _productService.CreateProductAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = result.ProductId }, ApiResponse<ProductDetailDto>.Success(result, 201));
        }

        [HttpPost("upload-image")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadImage(IFormFile? file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(ApiResponse<UploadProductImageDto>.Failure("Vui lòng chọn tệp ảnh hợp lệ."));
            }

            if (file.Length > MaxImageSizeBytes)
            {
                return BadRequest(ApiResponse<UploadProductImageDto>.Failure("Kích thước ảnh không được vượt quá 5MB."));
            }

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (string.IsNullOrEmpty(extension) || !AllowedImageExtensions.Contains(extension))
            {
                return BadRequest(ApiResponse<UploadProductImageDto>.Failure("Định dạng ảnh không được hỗ trợ. Chỉ chấp nhận: .jpg, .jpeg, .png, .webp, .gif."));
            }

            if (!string.IsNullOrWhiteSpace(file.ContentType) && !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(ApiResponse<UploadProductImageDto>.Failure("Tệp tải lên không phải là hình ảnh."));
            }

            var webRootPath = _environment.WebRootPath;
            if (string.IsNullOrWhiteSpace(webRootPath))
            {
                webRootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            }

            var uploadFolder = Path.Combine(webRootPath, "uploads", "products");
            Directory.CreateDirectory(uploadFolder);

            var fileName = $"{Guid.NewGuid():N}{extension}";
            var filePath = Path.Combine(uploadFolder, fileName);

            await using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var relativeUrl = $"/uploads/products/{fileName}";
            var fullUrl = $"{Request.Scheme}://{Request.Host}{relativeUrl}";

            return Ok(ApiResponse<UploadProductImageDto>.Success(new UploadProductImageDto
            {
                Url = fullUrl,
                RelativeUrl = relativeUrl,
                FileName = fileName,
                Size = file.Length
            }));
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateProductRequest request)
        {
            var success = await _productService.UpdateProductAsync(id, request);

            if (!success)
            {
                return NotFound(ApiResponse<bool>.Failure("Không tìm thấy sản phẩm để cập nhật."));
            }

            return Ok(ApiResponse<bool>.Success(true));
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var success = await _productService.DeleteProductAsync(id);

            if (!success)
            {
                return NotFound(ApiResponse<bool>.Failure("Không tìm thấy sản phẩm để xóa."));
            }

            return Ok(ApiResponse<bool>.Success(true));
        }
    }
}
