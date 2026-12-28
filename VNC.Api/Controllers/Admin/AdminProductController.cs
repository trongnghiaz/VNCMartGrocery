using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VNC.Application.Interfaces;
using VNC.Application.Interfaces.Excel;
using VNC.Application.Models;
using VNC.Application.Models.Admin.Products;
using VNC.Application.Models.Excel;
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
        private readonly IExcelImportService _excelImportService;
        private readonly IWebHostEnvironment _environment;

        public AdminProductController(
            IProductService productService,
            IExcelImportService excelImportService,
            IWebHostEnvironment environment)
        {
            _productService = productService;
            _excelImportService = excelImportService;
            _environment = environment;
        }

        [HttpGet]
        public async Task<IActionResult> GetProducts([FromQuery] GetProductsRequest request)
        {
            var result = await _productService.GetAdminProductsAsync(request);
            return Ok(ApiResponse<PagedResult<AdminProductDto>>.Success(result));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _productService.GetAdminProductByIdAsync(id);

            if (result == null)
            {
                return NotFound(ApiResponse<AdminProductDetailDto>.Failure("Không tìm thấy sản phẩm."));
            }

            return Ok(ApiResponse<AdminProductDetailDto>.Success(result));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateProductRequest request)
        {
            var result = await _productService.CreateProductAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = result.ProductId }, ApiResponse<AdminProductDetailDto>.Success(result, 201));
        }

        [HttpGet("import-template")]
        public IActionResult DownloadImportTemplate()
        {
            var (content, fileName) = _excelImportService.GenerateTemplate<ProductImportRow>();
            const string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            return File(content, contentType, fileName);
        }

        [HttpPost("import")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> ImportProducts(
            IFormFile? file,
            [FromQuery] bool allOrNothing = true,
            CancellationToken cancellationToken = default)
        {
            if (file == null)
            {
                var failure = ExcelImportResult.Failure("Vui lòng chọn file Excel (.xlsx) hợp lệ.");
                return BadRequest(new ApiResponse<ExcelImportResult>
                {
                    IsSuccess = false,
                    Data = failure,
                    ErrorMessage = failure.Message,
                    StatusCode = 400
                });
            }

            var options = new ExcelImportOptions
            {
                AllOrNothing = allOrNothing
            };

            var result = await _excelImportService.ImportAsync<ProductImportRow>(file, options, cancellationToken);
            if (!result.IsSuccess)
            {
                return BadRequest(new ApiResponse<ExcelImportResult>
                {
                    IsSuccess = false,
                    Data = result,
                    ErrorMessage = result.Message,
                    StatusCode = 400
                });
            }

            return Ok(ApiResponse<ExcelImportResult>.Success(result));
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
