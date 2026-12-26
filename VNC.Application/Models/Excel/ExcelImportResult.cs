namespace VNC.Application.Models.Excel
{
    public enum ExcelImportRowOutcome
    {
        Inserted,
        Updated,
        Skipped
    }

    public class ExcelRowError
    {
        public int RowNumber { get; set; }
        public string? ColumnName { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? RawValue { get; set; }
    }

    public class ExcelImportResult
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; } = string.Empty;
        public int TotalRows { get; set; }
        public int InsertedCount { get; set; }
        public int UpdatedCount { get; set; }
        public int SkippedCount { get; set; }
        public int FailedCount { get; set; }
        public int SuccessCount => InsertedCount + UpdatedCount;
        public long DurationMs { get; set; }
        public List<ExcelRowError> Errors { get; set; } = new();

        public void AddError(int rowNumber, string? columnName, string message, string? rawValue = null)
        {
            Errors.Add(new ExcelRowError
            {
                RowNumber = rowNumber,
                ColumnName = columnName,
                Message = message,
                RawValue = rawValue
            });
        }

        public static ExcelImportResult Failure(string message, List<ExcelRowError>? errors = null)
        {
            return new ExcelImportResult
            {
                IsSuccess = false,
                Message = message,
                Errors = errors ?? new List<ExcelRowError>()
            };
        }
    }
}
