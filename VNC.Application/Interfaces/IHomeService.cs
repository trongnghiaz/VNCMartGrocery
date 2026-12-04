

using VNC.Application.Models;
using VNC.Application.Models.Homes;

namespace VNC.Application.Interfaces
{
    public interface IHomeService
    {
        Task<List<CategoryProductDto>> GetCategoryProductsAsync();
    }
}
