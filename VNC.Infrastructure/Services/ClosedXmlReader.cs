using ClosedXML.Excel;
using System.Globalization;
using VNC.Application.Interfaces.Excel;
using VNC.Application.Models.Excel;

namespace VNC.Infrastructure.Services
{
    public class ClosedXmlReader : IExcelReader
    {
        public Task<ExcelReadResult> ReadAsync(
            Stream fileStream,
            ExcelImportOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(fileStream);
            options ??= new ExcelImportOptions();

            if (options.HeaderRowNumber < 1)
            {
                throw new ArgumentException("HeaderRowNumber phải lớn hơn hoặc bằng 1.");
            }

            if (options.DataStartRowNumber <= options.HeaderRowNumber)
            {
                throw new ArgumentException("DataStartRowNumber phải lớn hơn HeaderRowNumber.");
            }

            MemoryStream? bufferedStream = null;
            Stream sourceStream = fileStream;

            try
            {
                if (!fileStream.CanSeek)
                {
                    bufferedStream = new MemoryStream();
                    fileStream.CopyTo(bufferedStream);
                    bufferedStream.Position = 0;
                    sourceStream = bufferedStream;
                }
                else if (fileStream.Position != 0)
                {
                    fileStream.Position = 0;
                }

                using var workbook = new XLWorkbook(sourceStream);
                var worksheet = ResolveWorksheet(workbook, options);

                var headerMap = ReadHeaders(worksheet, options.HeaderRowNumber);
                if (headerMap.Count == 0)
                {
                    throw new ArgumentException($"Dòng tiêu đề ({options.HeaderRowNumber}) không có dữ liệu.");
                }

                var rows = new List<ExcelRowData>();
                var lastRowUsed = worksheet.LastRowUsed();
                var lastRowNumber = lastRowUsed?.RowNumber() ?? 0;

                for (var rowNumber = options.DataStartRowNumber; rowNumber <= lastRowNumber; rowNumber++)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var worksheetRow = worksheet.Row(rowNumber);
                    var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

                    foreach (var (colIndex, headerName) in headerMap)
                    {
                        var cell = worksheetRow.Cell(colIndex);
                        values[headerName] = ExtractCellValue(cell);
                    }

                    var rowData = new ExcelRowData(rowNumber, values);

                    if (options.SkipEmptyRows && rowData.IsEmpty())
                    {
                        continue;
                    }

                    if (rows.Count >= options.MaxRows)
                    {
                        throw new ArgumentException($"File Excel vượt quá giới hạn tối đa {options.MaxRows} dòng dữ liệu.");
                    }

                    rows.Add(rowData);
                }

                var result = new ExcelReadResult
                {
                    SheetName = worksheet.Name,
                    Headers = headerMap.Values.ToList(),
                    Rows = rows
                };

                return Task.FromResult(result);
            }
            finally
            {
                bufferedStream?.Dispose();
            }
        }

        private static IXLWorksheet ResolveWorksheet(XLWorkbook workbook, ExcelImportOptions options)
        {
            if (!string.IsNullOrWhiteSpace(options.SheetName))
            {
                var targetName = options.SheetName.Trim();
                var matched = workbook.Worksheets.FirstOrDefault(
                    ws => string.Equals(ws.Name, targetName, StringComparison.OrdinalIgnoreCase));

                if (matched == null)
                {
                    throw new ArgumentException($"Không tìm thấy sheet '{targetName}' trong file Excel.");
                }

                return matched;
            }

            if (options.SheetIndex < 1 || options.SheetIndex > workbook.Worksheets.Count)
            {
                throw new ArgumentException($"SheetIndex {options.SheetIndex} không hợp lệ. File có {workbook.Worksheets.Count} sheet.");
            }

            return workbook.Worksheet(options.SheetIndex);
        }

        private static Dictionary<int, string> ReadHeaders(IXLWorksheet worksheet, int headerRowNumber)
        {
            var headerRow = worksheet.Row(headerRowNumber);
            var firstCell = headerRow.FirstCellUsed();
            var lastCell = headerRow.LastCellUsed();

            var headerMap = new Dictionary<int, string>();
            if (firstCell == null || lastCell == null)
            {
                return headerMap;
            }

            var seenHeaders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (var col = firstCell.Address.ColumnNumber; col <= lastCell.Address.ColumnNumber; col++)
            {
                var rawHeader = ExtractCellValue(headerRow.Cell(col));
                if (string.IsNullOrWhiteSpace(rawHeader))
                {
                    continue;
                }

                var headerName = rawHeader.Trim();
                if (!seenHeaders.Add(headerName))
                {
                    throw new ArgumentException($"Tên cột tiêu đề bị trùng lặp: '{headerName}'.");
                }

                headerMap[col] = headerName;
            }

            return headerMap;
        }

        private static string? ExtractCellValue(IXLCell cell)
        {
            var value = cell.Value;

            if (value.IsBlank)
            {
                return null;
            }

            if (value.IsText)
            {
                var text = value.GetText().Trim();
                return string.IsNullOrEmpty(text) ? null : text;
            }

            if (value.IsDateTime)
            {
                return value.GetDateTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            }

            if (value.IsTimeSpan)
            {
                return value.GetTimeSpan().ToString("c", CultureInfo.InvariantCulture);
            }

            if (value.IsBoolean)
            {
                return value.GetBoolean() ? "true" : "false";
            }

            if (value.IsNumber)
            {
                var number = value.GetNumber();
                if (double.IsFinite(number) && Math.Abs(number) < (double)decimal.MaxValue / 2)
                {
                    return Convert.ToDecimal(number).ToString(CultureInfo.InvariantCulture);
                }

                return number.ToString(CultureInfo.InvariantCulture);
            }

            if (value.IsError)
            {
                return value.GetError().ToString();
            }

            var fallback = cell.GetFormattedString().Trim();
            return string.IsNullOrEmpty(fallback) ? null : fallback;
        }
    }
}
