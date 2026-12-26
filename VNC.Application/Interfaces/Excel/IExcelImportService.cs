using Microsoft.AspNetCore.Http;
using VNC.Application.Models.Excel;

namespace VNC.Application.Interfaces.Excel
{
    public interface IExcelImportService
    {
        /// <summary>
        /// Kiểm tra file upload (.xlsx, dung lượng, rỗng). Trả về chuỗi lỗi hoặc null nếu hợp lệ.
        /// </summary>
        string? ValidateFile(IFormFile? file, ExcelImportOptions? options = null);

        /// <summary>
        /// Chỉ đọc dữ liệu thô từ file .xlsx (tiêu đề + danh sách dòng).
        /// </summary>
        Task<ExcelReadResult> ReadAsync(
            Stream fileStream,
            ExcelImportOptions? options = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Import file .xlsx bằng handler đã được đăng ký sẵn trong DI cho kiểu TRow.
        /// </summary>
        Task<ExcelImportResult> ImportAsync<TRow>(
            IFormFile file,
            ExcelImportOptions? options = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Import file .xlsx bằng handler truyền trực tiếp.
        /// </summary>
        Task<ExcelImportResult> ImportAsync<TRow>(
            IFormFile file,
            IExcelImportHandler<TRow> handler,
            ExcelImportOptions? options = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Import từ Stream .xlsx bằng handler truyền trực tiếp.
        /// </summary>
        Task<ExcelImportResult> ImportAsync<TRow>(
            Stream fileStream,
            string fileName,
            IExcelImportHandler<TRow> handler,
            ExcelImportOptions? options = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Tạo file Excel mẫu (.xlsx) dựa trên handler đã đăng ký trong DI cho kiểu TRow.
        /// </summary>
        (byte[] Content, string FileName) GenerateTemplate<TRow>();

        /// <summary>
        /// Tạo file Excel mẫu (.xlsx) từ handler truyền trực tiếp.
        /// </summary>
        (byte[] Content, string FileName) GenerateTemplate<TRow>(IExcelImportHandler<TRow> handler);
    }
}
