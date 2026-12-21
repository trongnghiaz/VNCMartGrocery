using VNC.Application.Models;
using VNC.Application.Models.Products;

namespace VNC.Application.Interfaces
{
    public interface IProductService
    {
        Task<PagedResult<ProductDto>> GetProductsAsync(GetPublicProductsRequest request);
        Task<ProductDetailDto?> GetProductByIdAsync(int id);
        Task<PagedResult<ProductReviewDto>> GetProductReviewsAsync(int productId, int pageNumber = 1, int pageSize = 10);
        Task<ProductReviewDto> CreateProductReviewAsync(int productId, int customerId, CreateProductReviewRequest request);
        Task<ProductDetailDto> CreateProductAsync(CreateProductRequest request);
        Task<bool> UpdateProductAsync(int id, UpdateProductRequest request);
        Task<bool> DeleteProductAsync(int id);
        Task<ProductDetailDto?> GetAdminProductByIdAsync(int id);
        Task<PagedResult<ProductDto>> GetAdminProductsAsync(GetProductsRequest request);
    }
}
