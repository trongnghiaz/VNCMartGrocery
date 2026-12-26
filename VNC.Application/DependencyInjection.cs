
using Microsoft.Extensions.DependencyInjection;
using VNC.Application.Interfaces;
using VNC.Application.Interfaces.Excel;
using VNC.Application.Models.Products;
using VNC.Application.Services;
using VNC.Application.Services.Excel;
using VNC.Application.Services.Excel.Handlers;

namespace VNC.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            // 1. Tự động đăng ký AutoMapper (nếu bạn dùng để map Entity sang DTO)
            // services.AddAutoMapper(Assembly.GetExecutingAssembly());

            // 2. Đăng ký các nghiệp vụ ứng dụng (Application Services)
            services.AddScoped<IOrderService, OrderService>();
            services.AddScoped<IProductService, ProductService>();
            services.AddScoped<ICategoryService, CategoryService>();
            services.AddScoped<ICartService, CartService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddHttpContextAccessor();
            services.AddScoped<IUserContextService, UserContextService>();
            services.AddScoped<IAdminDashboardService, AdminDashboardService>();
            services.AddScoped<IAdminOrderService, AdminOrderService>();
            services.AddScoped<IAdminCustomerService, AdminCustomerService>();
            services.AddScoped<IAdminStaffService, AdminStaffService>();
            services.AddScoped<IAdminNotificationService, AdminNotificationService>();
            services.AddScoped<ISupportService, SupportService>();
            services.AddScoped<IHomeService, HomeService>();
            services.AddScoped<ICustomerService, CustomerService>();

            // Excel Import Services & Handlers
            services.AddScoped<IExcelImportService, ExcelImportService>();
            services.AddScoped<IExcelImportHandler<ProductImportRow>, ProductImportHandler>();
            // 3. Nếu bạn dùng MediatR cho mẫu thiết kế CQRS (Rất phổ biến trong Clean Architecture)
            // services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));


            return services;
        }
    }
}
