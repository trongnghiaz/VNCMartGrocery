namespace VNC.Application.Models.Excel
{
    public class ExcelReadResult
    {
        public string SheetName { get; set; } = string.Empty;
        public IReadOnlyList<string> Headers { get; set; } = Array.Empty<string>();
        public IReadOnlyList<ExcelRowData> Rows { get; set; } = Array.Empty<ExcelRowData>();
    }
}
