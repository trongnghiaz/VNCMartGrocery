using Microsoft.EntityFrameworkCore;
using VNC.Application.Interfaces;
using VNC.Application.Models;
using VNC.Application.Models.Products;
using VNC.Domain.Entities;

namespace VNC.Application.Services
{
    public class ProductService : IProductService
    {
        private readonly IAppDbContext _context;

        public ProductService(IAppDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<ProductDto>> GetProductsAsync(GetProductsRequest request)
        {
            request.PageNumber = Math.Max(1, request.PageNumber);
            request.PageSize = Math.Clamp(request.PageSize, 1, 100);

            var query = _context.Products
                .Include(p => p.Category)
                .Where(p => p.IsVisible)
                .AsQueryable();

            query = ApplyCommonFilters(query, request.SearchTerm, request.CategoryId);

            var items = ProjectToProductDto(query.OrderByDescending(p => p.CreatedAt));

            return await PagedResult<ProductDto>.CreateAsync(items, request.PageNumber, request.PageSize);
        }

        public async Task<ProductDetailDto?> GetProductByIdAsync(int id)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.ProductId == id && p.IsVisible);

            return product == null ? null : MapToProductDetailDto(product);
        }

        // 3. CREATE (Thêm sản phẩm mới)
        public async Task<ProductDetailDto> CreateProductAsync(CreateProductRequest request)
        {
            var categoryExists = await _context.Categories.AnyAsync(c => c.CategoryId == request.CategoryId);
            if (!categoryExists)
            {
                throw new ArgumentException("Danh mục không tồn tại.");
            }

            var product = new Product
            {
                ProductCode = request.ProductCode,
                ProductName = request.ProductName,
                Slug = request.Slug,
                CategoryId = request.CategoryId,
                Price = request.Price,
                OriginalPrice = request.OriginalPrice,
                Description = request.Description,
                ThumbnailUrl = request.ThumbnailUrl,
                StockQuantity = request.StockQuantity,
                IsVisible = true,
                CreatedAt = DateTime.Now
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return (await GetAdminProductByIdAsync(product.ProductId))!;
        }

        // 4. UPDATE (Sửa sản phẩm)
        public async Task<bool> UpdateProductAsync(int id, UpdateProductRequest request)
        {
            var product = await _context.Products.FirstOrDefaultAsync(p => p.ProductId == id);
            if (product == null) return false;

            var categoryExists = await _context.Categories.AnyAsync(c => c.CategoryId == request.CategoryId);
            if (!categoryExists)
            {
                throw new ArgumentException("Danh mục không tồn tại.");
            }

            product.ProductCode = request.ProductCode;
            product.ProductName = request.ProductName;
            product.Slug = request.Slug;
            product.CategoryId = request.CategoryId;
            product.Price = request.Price;
            product.OriginalPrice = request.OriginalPrice;
            product.Description = request.Description;
            product.ThumbnailUrl = request.ThumbnailUrl;
            product.StockQuantity = request.StockQuantity;
            product.IsVisible = request.IsVisible;

            await _context.SaveChangesAsync();
            return true;
        }

        // 5. DELETE (Xóa mềm sản phẩm)
        public async Task<bool> DeleteProductAsync(int id)
        {
            var product = await _context.Products.FirstOrDefaultAsync(p => p.ProductId == id);
            if (product == null) return false;

            product.IsVisible = false;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<PagedResult<ProductDto>> GetAdminProductsAsync(GetProductsRequest request)
        {
            request.PageNumber = Math.Max(1, request.PageNumber);
            request.PageSize = Math.Clamp(request.PageSize, 1, 100);

            var query = _context.Products
                .Include(p => p.Category)
                .AsQueryable();

            query = ApplyCommonFilters(query, request.SearchTerm, request.CategoryId);

            if (request.IsVisible.HasValue)
            {
                query = query.Where(p => p.IsVisible == request.IsVisible.Value);
            }

            var items = ProjectToProductDto(query.OrderByDescending(p => p.CreatedAt));

            return await PagedResult<ProductDto>.CreateAsync(items, request.PageNumber, request.PageSize);
        }

        public async Task<ProductDetailDto?> GetAdminProductByIdAsync(int id)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.ProductId == id);

            return product == null ? null : MapToProductDetailDto(product);
        }

        private static IQueryable<Product> ApplyCommonFilters(IQueryable<Product> query, string? searchTerm, int? categoryId)
        {
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim().ToLower();
                query = query.Where(p => p.ProductName.ToLower().Contains(term)
                                      || p.ProductCode.ToLower().Contains(term));
            }

            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
            }

            return query;
        }

        private static IQueryable<ProductDto> ProjectToProductDto(IQueryable<Product> query)
        {
            return query.Select(p => new ProductDto
            {
                ProductId = p.ProductId,
                ProductCode = p.ProductCode,
                ProductName = p.ProductName,
                Slug = p.Slug,
                Price = p.Price,
                OriginalPrice = p.OriginalPrice,
                ThumbnailUrl = p.ThumbnailUrl,
                StockQuantity = p.StockQuantity,
                RatingAverage = p.RatingAverage,
                IsVisible = p.IsVisible,
                CategoryId = p.CategoryId,
                CategoryName = p.Category != null ? p.Category.CategoryName : "Chưa phân loại"
            });
        }

        private static ProductDetailDto MapToProductDetailDto(Product product)
        {
            return new ProductDetailDto
            {
                ProductId = product.ProductId,
                ProductCode = product.ProductCode,
                ProductName = product.ProductName,
                Slug = product.Slug,
                Price = product.Price,
                OriginalPrice = product.OriginalPrice,
                Description = product.Description,
                ThumbnailUrl = product.ThumbnailUrl,
                StockQuantity = product.StockQuantity,
                RatingAverage = product.RatingAverage,
                IsVisible = product.IsVisible,
                CategoryId = product.CategoryId,
                CategoryName = product.Category?.CategoryName ?? "Chưa phân loại"
            };
        }
    }
}
