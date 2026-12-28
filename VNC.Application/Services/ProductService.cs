using Microsoft.EntityFrameworkCore;
using VNC.Application.Interfaces;
using VNC.Application.Models;
using VNC.Application.Models.Admin.Products;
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

        public async Task<PagedResult<ProductDto>> GetProductsAsync(GetPublicProductsRequest request)
        {
            request.PageNumber = Math.Max(1, request.PageNumber);
            request.PageSize = Math.Clamp(request.PageSize, 1, 100);

            if (request.MinPrice.HasValue && request.MaxPrice.HasValue && request.MinPrice > request.MaxPrice)
            {
                throw new ArgumentException("Giá tối thiểu không được lớn hơn giá tối đa.");
            }

            var query = _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Where(p => p.IsVisible)
                .AsQueryable();

            query = ApplyCommonFilters(query, request.SearchTerm, request.CategoryId);

            if (request.MinPrice.HasValue)
            {
                query = query.Where(p => p.Price >= request.MinPrice.Value);
            }

            if (request.MaxPrice.HasValue)
            {
                query = query.Where(p => p.Price <= request.MaxPrice.Value);
            }

            if (!string.IsNullOrWhiteSpace(request.Tag))
            {
                var tag = request.Tag.Trim().ToLower();
                query = query.Where(p => p.Tags != null && p.Tags.ToLower().Contains(tag));
            }

            query = ApplySorting(query, request.SortBy);

            return await ToPagedProductDtoAsync(query, request.PageNumber, request.PageSize);
        }

        public async Task<ProductDetailDto?> GetProductByIdAsync(int id)
        {
            var product = await _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Include(p => p.Images)
                .Include(p => p.Reviews)
                .FirstOrDefaultAsync(p => p.ProductId == id && p.IsVisible);

            return product == null ? null : MapToProductDetailDto(product);
        }

        public async Task<PagedResult<ProductReviewDto>> GetProductReviewsAsync(int productId, int pageNumber = 1, int pageSize = 10)
        {
            pageNumber = Math.Max(1, pageNumber);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var productExists = await _context.Products
                .AsNoTracking()
                .AnyAsync(p => p.ProductId == productId && p.IsVisible);

            if (!productExists)
            {
                throw new KeyNotFoundException("Không tìm thấy sản phẩm.");
            }

            var query = _context.ProductReviews
                .AsNoTracking()
                .Include(r => r.Customer)
                .Where(r => r.ProductId == productId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new ProductReviewDto
                {
                    ReviewId = r.ReviewId,
                    ProductId = r.ProductId,
                    CustomerId = r.CustomerId,
                    CustomerName = r.Customer.FullName ?? "Khách hàng",
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt
                });

            return await PagedResult<ProductReviewDto>.CreateAsync(query, pageNumber, pageSize);
        }

        public async Task<ProductReviewDto> CreateProductReviewAsync(int productId, int customerId, CreateProductReviewRequest request)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.ProductId == productId && p.IsVisible);

            if (product == null)
            {
                throw new KeyNotFoundException("Không tìm thấy sản phẩm.");
            }

            var customer = await _context.Customers
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.CustomerId == customerId && c.IsActive);

            if (customer == null)
            {
                throw new KeyNotFoundException("Không tìm thấy tài khoản khách hàng.");
            }

            var review = new ProductReview
            {
                ProductId = productId,
                CustomerId = customerId,
                Rating = request.Rating,
                Comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim(),
                CreatedAt = DateTime.Now
            };

            _context.ProductReviews.Add(review);
            await _context.SaveChangesAsync();

            var avgRating = await _context.ProductReviews
                .Where(r => r.ProductId == productId)
                .AverageAsync(r => (double)r.Rating);

            product.RatingAverage = Math.Round((decimal)avgRating, 1);
            await _context.SaveChangesAsync();

            return new ProductReviewDto
            {
                ReviewId = review.ReviewId,
                ProductId = review.ProductId,
                CustomerId = review.CustomerId,
                CustomerName = customer.FullName ?? "Khách hàng",
                Rating = review.Rating,
                Comment = review.Comment,
                CreatedAt = review.CreatedAt
            };
        }

        // 3. CREATE (Thêm sản phẩm mới)
        public async Task<AdminProductDetailDto> CreateProductAsync(CreateProductRequest request)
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
                ImportPrice = request.ImportPrice ?? 0m,
                Description = request.Description,
                ThumbnailUrl = request.ThumbnailUrl,
                Unit = string.IsNullOrWhiteSpace(request.Unit) ? null : request.Unit.Trim(),
                NutritionInfo = string.IsNullOrWhiteSpace(request.NutritionInfo) ? null : request.NutritionInfo.Trim(),
                Tags = string.IsNullOrWhiteSpace(request.Tags) ? null : request.Tags.Trim(),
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
            if (request.ImportPrice.HasValue)
            {
                product.ImportPrice = request.ImportPrice.Value;
            }
            product.Description = request.Description;
            product.ThumbnailUrl = request.ThumbnailUrl;
            product.Unit = string.IsNullOrWhiteSpace(request.Unit) ? null : request.Unit.Trim();
            product.NutritionInfo = string.IsNullOrWhiteSpace(request.NutritionInfo) ? null : request.NutritionInfo.Trim();
            product.Tags = string.IsNullOrWhiteSpace(request.Tags) ? null : request.Tags.Trim();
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

        public async Task<PagedResult<AdminProductDto>> GetAdminProductsAsync(GetProductsRequest request)
        {
            request.PageNumber = Math.Max(1, request.PageNumber);
            request.PageSize = Math.Clamp(request.PageSize, 1, 100);

            var query = _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .AsQueryable();

            query = ApplyCommonFilters(query, request.SearchTerm, request.CategoryId);

            if (request.IsVisible.HasValue)
            {
                query = query.Where(p => p.IsVisible == request.IsVisible.Value);
            }

            return await ToPagedAdminProductDtoAsync(query.OrderByDescending(p => p.CreatedAt), request.PageNumber, request.PageSize);
        }

        public async Task<AdminProductDetailDto?> GetAdminProductByIdAsync(int id)
        {
            var product = await _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Include(p => p.Images)
                .Include(p => p.Reviews)
                .FirstOrDefaultAsync(p => p.ProductId == id);

            return product == null ? null : MapToAdminProductDetailDto(product);
        }

        public static List<string> ParseTags(string? rawTags)
        {
            if (string.IsNullOrWhiteSpace(rawTags))
            {
                return new List<string>();
            }

            return rawTags
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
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

        private static IQueryable<Product> ApplySorting(IQueryable<Product> query, string? sortBy)
        {
            return sortBy?.Trim().ToLowerInvariant() switch
            {
                "price_asc" => query.OrderBy(p => p.Price).ThenByDescending(p => p.CreatedAt),
                "price_desc" => query.OrderByDescending(p => p.Price).ThenByDescending(p => p.CreatedAt),
                "rating_desc" => query.OrderByDescending(p => p.RatingAverage).ThenByDescending(p => p.CreatedAt),
                "newest" or null or "" => query.OrderByDescending(p => p.CreatedAt),
                _ => throw new ArgumentException("Giá trị sortBy không hợp lệ. Hỗ trợ: newest, price_asc, price_desc, rating_desc.")
            };
        }

        private static async Task<PagedResult<ProductDto>> ToPagedProductDtoAsync(IQueryable<Product> query, int pageNumber, int pageSize)
        {
            var totalCount = await query.CountAsync();

            var rawItems = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new
                {
                    p.ProductId,
                    p.ProductCode,
                    p.ProductName,
                    p.Slug,
                    p.Price,
                    p.OriginalPrice,
                    p.ThumbnailUrl,
                    p.Unit,
                    p.Tags,
                    p.StockQuantity,
                    p.RatingAverage,
                    ReviewCount = p.Reviews.Count,
                    p.IsVisible,
                    p.CategoryId,
                    CategoryName = p.Category != null ? p.Category.CategoryName : "Chưa phân loại"
                })
                .ToListAsync();

            var items = rawItems.Select(p => new ProductDto
            {
                ProductId = p.ProductId,
                ProductCode = p.ProductCode,
                ProductName = p.ProductName,
                Slug = p.Slug,
                Price = p.Price,
                OriginalPrice = p.OriginalPrice,
                ThumbnailUrl = p.ThumbnailUrl,
                Unit = p.Unit,
                Tags = ParseTags(p.Tags),
                StockQuantity = p.StockQuantity,
                RatingAverage = p.RatingAverage,
                ReviewCount = p.ReviewCount,
                IsVisible = p.IsVisible,
                CategoryId = p.CategoryId,
                CategoryName = p.CategoryName
            }).ToList();

            return new PagedResult<ProductDto>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }

        private static async Task<PagedResult<AdminProductDto>> ToPagedAdminProductDtoAsync(IQueryable<Product> query, int pageNumber, int pageSize)
        {
            var totalCount = await query.CountAsync();

            var rawItems = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new
                {
                    p.ProductId,
                    p.ProductCode,
                    p.ProductName,
                    p.Slug,
                    p.Price,
                    p.OriginalPrice,
                    p.ImportPrice,
                    p.ThumbnailUrl,
                    p.Unit,
                    p.Tags,
                    p.StockQuantity,
                    p.RatingAverage,
                    ReviewCount = p.Reviews.Count,
                    p.IsVisible,
                    p.CategoryId,
                    CategoryName = p.Category != null ? p.Category.CategoryName : "Chưa phân loại"
                })
                .ToListAsync();

            var items = rawItems.Select(p => new AdminProductDto
            {
                ProductId = p.ProductId,
                ProductCode = p.ProductCode,
                ProductName = p.ProductName,
                Slug = p.Slug,
                Price = p.Price,
                OriginalPrice = p.OriginalPrice,
                ImportPrice = p.ImportPrice,
                ThumbnailUrl = p.ThumbnailUrl,
                Unit = p.Unit,
                Tags = ParseTags(p.Tags),
                StockQuantity = p.StockQuantity,
                RatingAverage = p.RatingAverage,
                ReviewCount = p.ReviewCount,
                IsVisible = p.IsVisible,
                CategoryId = p.CategoryId,
                CategoryName = p.CategoryName
            }).ToList();

            return new PagedResult<AdminProductDto>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }

        private static ProductDetailDto MapToProductDetailDto(Product product)
        {
            var gallery = GetGalleryImages(product);

            return new ProductDetailDto
            {
                ProductId = product.ProductId,
                ProductCode = product.ProductCode,
                ProductName = product.ProductName,
                Slug = product.Slug,
                Price = product.Price,
                OriginalPrice = product.OriginalPrice,
                Description = product.Description,
                NutritionInfo = product.NutritionInfo,
                ThumbnailUrl = product.ThumbnailUrl,
                Images = gallery,
                Unit = product.Unit,
                Tags = ParseTags(product.Tags),
                StockQuantity = product.StockQuantity,
                RatingAverage = product.RatingAverage,
                ReviewCount = product.Reviews.Count,
                IsVisible = product.IsVisible,
                CategoryId = product.CategoryId,
                CategoryName = product.Category?.CategoryName ?? "Chưa phân loại"
            };
        }

        private static AdminProductDetailDto MapToAdminProductDetailDto(Product product)
        {
            var gallery = GetGalleryImages(product);

            return new AdminProductDetailDto
            {
                ProductId = product.ProductId,
                ProductCode = product.ProductCode,
                ProductName = product.ProductName,
                Slug = product.Slug,
                Price = product.Price,
                OriginalPrice = product.OriginalPrice,
                ImportPrice = product.ImportPrice,
                Description = product.Description,
                NutritionInfo = product.NutritionInfo,
                ThumbnailUrl = product.ThumbnailUrl,
                Images = gallery,
                Unit = product.Unit,
                Tags = ParseTags(product.Tags),
                StockQuantity = product.StockQuantity,
                RatingAverage = product.RatingAverage,
                ReviewCount = product.Reviews.Count,
                IsVisible = product.IsVisible,
                CategoryId = product.CategoryId,
                CategoryName = product.Category?.CategoryName ?? "Chưa phân loại"
            };
        }

        private static List<string> GetGalleryImages(Product product)
        {
            var gallery = product.Images
                .Select(i => i.ImageUrl)
                .Where(u => !string.IsNullOrWhiteSpace(u))
                .ToList();

            if (!string.IsNullOrWhiteSpace(product.ThumbnailUrl) && !gallery.Contains(product.ThumbnailUrl))
            {
                gallery.Insert(0, product.ThumbnailUrl);
            }

            return gallery;
        }
    }
}
