using System.Net;
using System.Text.Json;
using VNC.Application.Models;

namespace VNC.Api.Middlewares
{
    public class ExceptionHandlingMiddleware
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private readonly RequestDelegate _next; // Luân chuyển request sang thành phần tiếp theo
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;

        public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Một lỗi không mong muốn đã xảy ra: {Message}", ex.Message);
                await HandleExceptionAsync(context, ex);
            }
        }

        private static Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            context.Response.ContentType = "application/json";

            // 1. PHÂN LOẠI MÃ LỖI HTTP DỰA TRÊN KIỂU EXCEPTION HOẶC MESSAGE
            if (exception is UnauthorizedAccessException)
            {
                context.Response.StatusCode = (int)HttpStatusCode.Forbidden;
            }
            else if (exception is KeyNotFoundException)
            {
                context.Response.StatusCode = (int)HttpStatusCode.NotFound;
            }
            else if (exception is ArgumentException ||
                     exception is InvalidOperationException ||
                     exception.Message.Contains("không tồn tại", StringComparison.OrdinalIgnoreCase) ||
                     exception.Message.Contains("không đủ tồn kho", StringComparison.OrdinalIgnoreCase) ||
                     exception.Message.Contains("không còn được bán", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
            }
            else
            {
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            }

            // 2. THỐNG NHẤT ĐỊNH DẠNG PHẢN HỒI THEO ApiResponse<object>
            var errorMessage = context.Response.StatusCode == (int)HttpStatusCode.InternalServerError
                ? "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau."
                : exception.Message;

            var response = ApiResponse<object>.Failure(errorMessage, context.Response.StatusCode);

            var jsonResponse = JsonSerializer.Serialize(response, JsonOptions);

            return context.Response.WriteAsync(jsonResponse);
        }
    }
}
