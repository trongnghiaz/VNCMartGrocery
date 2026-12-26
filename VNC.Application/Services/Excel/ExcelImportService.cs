using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using VNC.Application.Interfaces;
using VNC.Application.Interfaces.Excel;
using VNC.Application.Models.Excel;

namespace VNC.Application.Services.Excel
{
    public class ExcelImportService : IExcelImportService
    {
        private const string AllowedExtension = ".xlsx";

        private readonly IExcelReader _excelReader;
        private readonly IExcelTemplateWriter _templateWriter;
        private readonly IAppDbContext _context;
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<ExcelImportService> _logger;

        public ExcelImportService(
            IExcelReader excelReader,
            IExcelTemplateWriter templateWriter,
            IAppDbContext context,
            IServiceProvider serviceProvider,
            ILogger<ExcelImportService> logger)
        {
            _excelReader = excelReader;
            _templateWriter = templateWriter;
            _context = context;
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        public string? ValidateFile(IFormFile? file, ExcelImportOptions? options = null)
        {
            options ??= new ExcelImportOptions();

            if (file == null || file.Length == 0)
            {
                return "Vui lòng chọn file Excel (.xlsx) hợp lệ.";
            }

            if (file.Length > options.MaxFileSizeBytes)
            {
                var maxMb = options.MaxFileSizeBytes / (1024 * 1024);
                return $"Dung lượng file không được vượt quá {maxMb}MB.";
            }

            var extension = Path.GetExtension(file.FileName);
            if (!string.Equals(extension, AllowedExtension, StringComparison.OrdinalIgnoreCase))
            {
                return "Định dạng file không được hỗ trợ. Chỉ chấp nhận file .xlsx.";
            }

            return null;
        }

        public Task<ExcelReadResult> ReadAsync(
            Stream fileStream,
            ExcelImportOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            return _excelReader.ReadAsync(fileStream, options, cancellationToken);
        }

        public Task<ExcelImportResult> ImportAsync<TRow>(
            IFormFile file,
            ExcelImportOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            var handler = _serviceProvider.GetService<IExcelImportHandler<TRow>>()
                ?? throw new InvalidOperationException(
                    $"Chưa đăng ký IExcelImportHandler<{typeof(TRow).Name}> trong Dependency Injection.");

            return ImportAsync(file, handler, options, cancellationToken);
        }

        public async Task<ExcelImportResult> ImportAsync<TRow>(
            IFormFile file,
            IExcelImportHandler<TRow> handler,
            ExcelImportOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            options ??= new ExcelImportOptions();

            var fileError = ValidateFile(file, options);
            if (fileError != null)
            {
                return ExcelImportResult.Failure(fileError);
            }

            await using var stream = file.OpenReadStream();
            return await ImportAsync(stream, file.FileName, handler, options, cancellationToken);
        }

        public (byte[] Content, string FileName) GenerateTemplate<TRow>()
        {
            var handler = _serviceProvider.GetService<IExcelImportHandler<TRow>>()
                ?? throw new InvalidOperationException(
                    $"Chưa đăng ký IExcelImportHandler<{typeof(TRow).Name}> trong Dependency Injection.");

            return GenerateTemplate(handler);
        }

        public (byte[] Content, string FileName) GenerateTemplate<TRow>(IExcelImportHandler<TRow> handler)
        {
            ArgumentNullException.ThrowIfNull(handler);

            var definition = handler.GetTemplateDefinition();
            var content = _templateWriter.GenerateTemplate(definition);
            var fileName = string.IsNullOrWhiteSpace(definition.FileName)
                ? "import-template.xlsx"
                : definition.FileName.Trim();

            if (!fileName.EndsWith(AllowedExtension, StringComparison.OrdinalIgnoreCase))
            {
                fileName += AllowedExtension;
            }

            return (content, fileName);
        }

        public async Task<ExcelImportResult> ImportAsync<TRow>(
            Stream fileStream,
            string fileName,
            IExcelImportHandler<TRow> handler,
            ExcelImportOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(fileStream);
            ArgumentNullException.ThrowIfNull(handler);
            options ??= new ExcelImportOptions();

            var stopwatch = Stopwatch.StartNew();

            var extension = Path.GetExtension(fileName);
            if (!string.Equals(extension, AllowedExtension, StringComparison.OrdinalIgnoreCase))
            {
                return FinalizeResult(
                    ExcelImportResult.Failure("Định dạng file không được hỗ trợ. Chỉ chấp nhận file .xlsx."),
                    stopwatch);
            }

            ExcelReadResult readResult;
            try
            {
                readResult = await _excelReader.ReadAsync(fileStream, options, cancellationToken);
            }
            catch (ArgumentException ex)
            {
                return FinalizeResult(ExcelImportResult.Failure(ex.Message), stopwatch);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không thể đọc file Excel '{FileName}'.", fileName);
                return FinalizeResult(
                    ExcelImportResult.Failure("Không thể đọc file Excel. Vui lòng kiểm tra định dạng tệp .xlsx."),
                    stopwatch);
            }

            var headerValidationError = ValidateRequiredColumns(readResult.Headers, handler.RequiredColumns);
            if (headerValidationError != null)
            {
                return FinalizeResult(ExcelImportResult.Failure(headerValidationError), stopwatch);
            }

            if (readResult.Rows.Count == 0)
            {
                return FinalizeResult(
                    ExcelImportResult.Failure("File Excel không có dòng dữ liệu nào để import."),
                    stopwatch);
            }

            var result = new ExcelImportResult
            {
                TotalRows = readResult.Rows.Count
            };

            try
            {
                await handler.PrepareAsync(readResult.Rows, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi chuẩn bị dữ liệu import cho {RowType}.", typeof(TRow).Name);
                return FinalizeResult(
                    ExcelImportResult.Failure("Đã xảy ra lỗi khi chuẩn bị dữ liệu import."),
                    stopwatch);
            }

            var validRows = new List<(int RowNumber, TRow Item)>();

            foreach (var row in readResult.Rows)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var rowErrors = new List<ExcelRowError>();
                TRow? mapped = default;

                try
                {
                    mapped = handler.Map(row, rowErrors);

                    if (mapped != null && rowErrors.Count == 0)
                    {
                        await handler.ValidateAsync(mapped, row.RowNumber, rowErrors, cancellationToken);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Lỗi mapping/validate tại dòng {RowNumber} ({RowType}).", row.RowNumber, typeof(TRow).Name);
                    rowErrors.Add(new ExcelRowError
                    {
                        RowNumber = row.RowNumber,
                        Message = ex.Message
                    });
                }

                if (mapped == null || rowErrors.Count > 0)
                {
                    result.FailedCount++;
                    result.Errors.AddRange(rowErrors);
                    continue;
                }

                validRows.Add((row.RowNumber, mapped));
            }

            if (options.AllOrNothing && result.FailedCount > 0)
            {
                result.IsSuccess = false;
                result.Message = $"Phát hiện {result.FailedCount}/{result.TotalRows} dòng dữ liệu không hợp lệ. Không có dữ liệu nào được lưu.";
                return FinalizeResult(result, stopwatch);
            }

            if (validRows.Count == 0)
            {
                result.IsSuccess = false;
                result.Message = "Không có dòng dữ liệu hợp lệ nào để import.";
                return FinalizeResult(result, stopwatch);
            }

            try
            {
                await PersistValidRowsAsync(validRows, handler, result, options, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lưu dữ liệu import cho {RowType}.", typeof(TRow).Name);
                result.InsertedCount = 0;
                result.UpdatedCount = 0;
                result.SkippedCount = 0;
                result.IsSuccess = false;
                result.Message = "Đã xảy ra lỗi khi lưu dữ liệu vào hệ thống. Toàn bộ thay đổi đã được hoàn tác.";
                return FinalizeResult(result, stopwatch);
            }

            result.IsSuccess = result.FailedCount == 0;
            result.Message = result.FailedCount == 0
                ? $"Import thành công {result.SuccessCount}/{result.TotalRows} dòng (thêm mới: {result.InsertedCount}, cập nhật: {result.UpdatedCount}, bỏ qua: {result.SkippedCount})."
                : $"Import hoàn tất với cảnh báo: thành công {result.SuccessCount}/{result.TotalRows} dòng (thêm mới: {result.InsertedCount}, cập nhật: {result.UpdatedCount}, bỏ qua: {result.SkippedCount}, lỗi: {result.FailedCount}).";

            return FinalizeResult(result, stopwatch);
        }

        private async Task PersistValidRowsAsync<TRow>(
            List<(int RowNumber, TRow Item)> validRows,
            IExcelImportHandler<TRow> handler,
            ExcelImportResult result,
            ExcelImportOptions options,
            CancellationToken cancellationToken)
        {
            var strategy = _context.Database.CreateExecutionStrategy();

            await strategy.ExecuteAsync(async () =>
            {
                var inserted = 0;
                var updated = 0;
                var skipped = 0;

                if (options.UseTransaction)
                {
                    await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

                    foreach (var (rowNumber, item) in validRows)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var outcome = await handler.ProcessAsync(item, rowNumber, cancellationToken);
                        AccumulateOutcome(outcome, ref inserted, ref updated, ref skipped);
                    }

                    await _context.SaveChangesAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);
                }
                else
                {
                    foreach (var (rowNumber, item) in validRows)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var outcome = await handler.ProcessAsync(item, rowNumber, cancellationToken);
                        AccumulateOutcome(outcome, ref inserted, ref updated, ref skipped);
                    }

                    await _context.SaveChangesAsync(cancellationToken);
                }

                result.InsertedCount = inserted;
                result.UpdatedCount = updated;
                result.SkippedCount = skipped;
            });
        }

        private static void AccumulateOutcome(
            ExcelImportRowOutcome outcome,
            ref int inserted,
            ref int updated,
            ref int skipped)
        {
            switch (outcome)
            {
                case ExcelImportRowOutcome.Inserted:
                    inserted++;
                    break;
                case ExcelImportRowOutcome.Updated:
                    updated++;
                    break;
                case ExcelImportRowOutcome.Skipped:
                    skipped++;
                    break;
            }
        }

        private static string? ValidateRequiredColumns(
            IReadOnlyList<string> headers,
            IReadOnlyList<string> requiredColumns)
        {
            if (requiredColumns.Count == 0)
            {
                return null;
            }

            var headerSet = new HashSet<string>(headers, StringComparer.OrdinalIgnoreCase);
            var missingColumns = requiredColumns
                .Where(col => !headerSet.Contains(col))
                .ToList();

            if (missingColumns.Count == 0)
            {
                return null;
            }

            return $"File Excel thiếu các cột bắt buộc: {string.Join(", ", missingColumns)}.";
        }

        private static ExcelImportResult FinalizeResult(ExcelImportResult result, Stopwatch stopwatch)
        {
            stopwatch.Stop();
            result.DurationMs = stopwatch.ElapsedMilliseconds;
            return result;
        }
    }
}
