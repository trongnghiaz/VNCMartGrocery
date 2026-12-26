using VNC.Application.Models.Excel;

namespace VNC.Application.Interfaces.Excel
{
    /// <summary>
    /// Quy định cách map, validate và xử lý import cho từng entity/bảng cụ thể.
    /// </summary>
    public interface IExcelImportHandler<TRow>
    {
        /// <summary>
        /// Danh sách tên cột bắt buộc phải có trong dòng tiêu đề của file Excel.
        /// </summary>
        IReadOnlyList<string> RequiredColumns => Array.Empty<string>();

        /// <summary>
        /// Nạp trước dữ liệu tham chiếu (ví dụ danh mục, bản ghi đã tồn tại) để tránh query N+1.
        /// </summary>
        Task PrepareAsync(
            IReadOnlyList<ExcelRowData> rows,
            CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <summary>
        /// Chuyển đổi dữ liệu thô từ 1 dòng Excel sang model/DTO tương ứng.
        /// </summary>
        TRow? Map(ExcelRowData row, ICollection<ExcelRowError> errors);

        /// <summary>
        /// Kiểm tra tính hợp lệ nghiệp vụ của dữ liệu sau khi map.
        /// </summary>
        Task ValidateAsync(
            TRow item,
            int rowNumber,
            ICollection<ExcelRowError> errors,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Khai báo cấu trúc file Excel mẫu dùng để import.
        /// </summary>
        ExcelTemplateDefinition GetTemplateDefinition() => new();

        /// <summary>
        /// Thực hiện thêm mới / cập nhật / bỏ qua entity trong DbContext (chưa cần gọi SaveChangesAsync).
        /// </summary>
        Task<ExcelImportRowOutcome> ProcessAsync(
            TRow item,
            int rowNumber,
            CancellationToken cancellationToken = default);
    }
}
