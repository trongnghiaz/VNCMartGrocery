
using VNC.Application.Interfaces;
using VNC.Application.Models.Homes;
using VNC.Application.Models.Products;

namespace VNC.Application.Services
{
    public class HomeService: IHomeService
    {
        private readonly IAppDbContext _context;

        public HomeService(IAppDbContext context)
        {
            _context = context;
        }

        public Task<List<CategoryProductDto>> GetCategoryProductsAsync()
        {
            var categoryProducts = _context.Categories
                .Where(c => c.IsVisible).OrderBy(c => c.DisplayOrder)
                .Select(c => new CategoryProductDto
                {
                    CategoryId = c.CategoryId,
                    CategoryName = c.CategoryName,
                    ProductCount = c.Products.Count(),
                    Products = c.Products.Take(6).Select(p => new ProductDto
                    {
                        ProductId = p.ProductId,
                        ProductName = p.ProductName,
                        Price = p.Price,
                        ThumbnailUrl = p.ThumbnailUrl,
                        IsVisible = p.IsVisible,
                        CategoryId = p.CategoryId
                    }).ToList()
                }).ToList();
            return Task.FromResult(categoryProducts);
        }
    }
}
