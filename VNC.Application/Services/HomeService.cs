
using Microsoft.EntityFrameworkCore;
using VNC.Application.Interfaces;
using VNC.Application.Models.Homes;
using VNC.Application.Models.Products;

namespace VNC.Application.Services
{
    public class HomeService : IHomeService
    {
        private readonly IAppDbContext _context;

        public HomeService(IAppDbContext context)
        {
            _context = context;
        }

        public async Task<List<CategoryProductDto>> GetCategoryProductsAsync()
        {
            var rawCategories = await _context.Categories
                .AsNoTracking()
                .Where(c => c.IsVisible)
                .OrderBy(c => c.DisplayOrder)
                .Select(c => new
                {
                    c.CategoryId,
                    c.CategoryName,
                    c.Slug,
                    ProductCount = c.Products.Count(p => p.IsVisible),
                    Products = c.Products
                        .Where(p => p.IsVisible)
                        .OrderByDescending(p => p.CreatedAt)
                        .Take(6)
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
                            CategoryName = c.CategoryName
                        })
                        .ToList()
                })
                .ToListAsync();

            return rawCategories.Select(c => new CategoryProductDto
            {
                CategoryId = c.CategoryId,
                CategoryName = c.CategoryName,
                Slug = c.Slug,
                ProductCount = c.ProductCount,
                Products = c.Products.Select(p => new ProductDto
                {
                    ProductId = p.ProductId,
                    ProductCode = p.ProductCode,
                    ProductName = p.ProductName,
                    Slug = p.Slug,
                    Price = p.Price,
                    OriginalPrice = p.OriginalPrice,
                    ThumbnailUrl = p.ThumbnailUrl,
                    Unit = p.Unit,
                    Tags = ProductService.ParseTags(p.Tags),
                    StockQuantity = p.StockQuantity,
                    RatingAverage = p.RatingAverage,
                    ReviewCount = p.ReviewCount,
                    IsVisible = p.IsVisible,
                    CategoryId = p.CategoryId,
                    CategoryName = p.CategoryName
                }).ToList()
            }).ToList();
        }
    }
}
