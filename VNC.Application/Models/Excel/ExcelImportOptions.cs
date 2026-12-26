namespace VNC.Application.Models.Excel
{
    public class ExcelImportOptions
    {
        /// <summary>
        /// Tên sheet cần đọc. Nếu để trống sẽ đọc theo SheetIndex.
        /// </summary>
        public string? SheetName { get; set; }

        /// <summary>
        /// Vị trí sheet cần đọc (bắt đầu từ 1).
        /// </summary>
        public int SheetIndex { get; set; } = 1;

        /// <summary>
        /// Dòng chứa tiêu đề cột (bắt đầu từ 1).
        /// </summary>
        public int HeaderRowNumber { get; set; } = 1;

        /// <summary>
        /// Dòng bắt đầu dữ liệu (bắt đầu từ 1).
        /// </summary>
        public int DataStartRowNumber { get; set; } = 2;

        /// <summary>
        /// Bỏ qua các dòng hoàn toàn trống.
        /// </summary>
        public bool SkipEmptyRows { get; set; } = true;

        /// <summary>
        /// Thực thi lưu DB trong transaction (hỗ trợ rollback nếu gặp lỗi).
        /// </summary>
        public bool UseTransaction { get; set; } = true;

        /// <summary>
        /// true: Nếu có bất kỳ dòng nào lỗi mapping/validate thì không ghi dòng nào vào DB.
        /// false: Bỏ qua dòng lỗi và vẫn import các dòng hợp lệ.
        /// </summary>
        public bool AllOrNothing { get; set; } = true;

        /// <summary>
        /// Số dòng dữ liệu tối đa cho mỗi lần import.
        /// </summary>
        public int MaxRows { get; set; } = 10000;

        /// <summary>
        /// Dung lượng file tối đa (mặc định 10MB).
        /// </summary>
        public long MaxFileSizeBytes { get; set; } = 10 * 1024 * 1024;
    }
}
