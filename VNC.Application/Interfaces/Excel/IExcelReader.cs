using VNC.Application.Models.Excel;

namespace VNC.Application.Interfaces.Excel
{
    public interface IExcelReader
    {
        Task<ExcelReadResult> ReadAsync(
            Stream fileStream,
            ExcelImportOptions? options = null,
            CancellationToken cancellationToken = default);
    }
}
