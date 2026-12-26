using System.Globalization;

namespace VNC.Application.Models.Excel
{
    public class ExcelRowData
    {
        private readonly Dictionary<string, string?> _values;

        public int RowNumber { get; }
        public IReadOnlyDictionary<string, string?> Values => _values;

        public ExcelRowData(int rowNumber, IDictionary<string, string?> values)
        {
            RowNumber = rowNumber;
            _values = new Dictionary<string, string?>(values, StringComparer.OrdinalIgnoreCase);
        }

        public bool HasColumn(string columnName) => _values.ContainsKey(columnName);

        public bool IsEmpty() => _values.Values.All(string.IsNullOrWhiteSpace);

        public string? GetString(string columnName)
        {
            if (!_values.TryGetValue(columnName, out var value) || string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            return value.Trim();
        }

        public string? GetFirstAvailableString(params string[] columnNames)
        {
            foreach (var columnName in columnNames)
            {
                var value = GetString(columnName);
                if (value != null)
                {
                    return value;
                }
            }

            return null;
        }

        public string? GetRequiredString(
            string columnName,
            ICollection<ExcelRowError> errors,
            int? maxLength = null,
            string? displayName = null)
        {
            var label = displayName ?? columnName;
            var value = GetString(columnName);

            if (string.IsNullOrWhiteSpace(value))
            {
                errors.Add(new ExcelRowError
                {
                    RowNumber = RowNumber,
                    ColumnName = columnName,
                    Message = $"{label} là bắt buộc."
                });
                return null;
            }

            if (maxLength.HasValue && value.Length > maxLength.Value)
            {
                errors.Add(new ExcelRowError
                {
                    RowNumber = RowNumber,
                    ColumnName = columnName,
                    Message = $"{label} không được vượt quá {maxLength.Value} ký tự.",
                    RawValue = value
                });
            }

            return value;
        }

        public int GetInt(
            string columnName,
            ICollection<ExcelRowError> errors,
            bool required = false,
            int defaultValue = 0,
            string? displayName = null)
        {
            var label = displayName ?? columnName;
            var raw = GetString(columnName);

            if (raw == null)
            {
                if (required)
                {
                    errors.Add(new ExcelRowError
                    {
                        RowNumber = RowNumber,
                        ColumnName = columnName,
                        Message = $"{label} là bắt buộc."
                    });
                }
                return defaultValue;
            }

            if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ||
                int.TryParse(raw, NumberStyles.Integer, CultureInfo.CurrentCulture, out parsed))
            {
                return parsed;
            }

            // Hỗ trợ trường hợp Excel lưu số nguyên dưới dạng "10.0"
            if (decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var decValue) &&
                decimal.Truncate(decValue) == decValue &&
                decValue >= int.MinValue && decValue <= int.MaxValue)
            {
                return (int)decValue;
            }

            errors.Add(new ExcelRowError
            {
                RowNumber = RowNumber,
                ColumnName = columnName,
                Message = $"{label} phải là số nguyên hợp lệ.",
                RawValue = raw
            });
            return defaultValue;
        }

        public int? GetNullableInt(
            string columnName,
            ICollection<ExcelRowError> errors,
            string? displayName = null)
        {
            var raw = GetString(columnName);
            if (raw == null) return null;

            return GetInt(columnName, errors, required: false, defaultValue: 0, displayName: displayName);
        }

        public decimal GetDecimal(
            string columnName,
            ICollection<ExcelRowError> errors,
            bool required = false,
            decimal defaultValue = 0,
            string? displayName = null)
        {
            var label = displayName ?? columnName;
            var raw = GetString(columnName);

            if (raw == null)
            {
                if (required)
                {
                    errors.Add(new ExcelRowError
                    {
                        RowNumber = RowNumber,
                        ColumnName = columnName,
                        Message = $"{label} là bắt buộc."
                    });
                }
                return defaultValue;
            }

            if (decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) ||
                decimal.TryParse(raw, NumberStyles.Number, CultureInfo.CurrentCulture, out parsed))
            {
                return parsed;
            }

            errors.Add(new ExcelRowError
            {
                RowNumber = RowNumber,
                ColumnName = columnName,
                Message = $"{label} phải là số hợp lệ.",
                RawValue = raw
            });
            return defaultValue;
        }

        public decimal? GetNullableDecimal(
            string columnName,
            ICollection<ExcelRowError> errors,
            string? displayName = null)
        {
            var raw = GetString(columnName);
            if (raw == null) return null;

            return GetDecimal(columnName, errors, required: false, defaultValue: 0, displayName: displayName);
        }

        public bool GetBool(
            string columnName,
            ICollection<ExcelRowError> errors,
            bool defaultValue = true,
            string? displayName = null)
        {
            var label = displayName ?? columnName;
            var raw = GetString(columnName);
            if (raw == null) return defaultValue;

            switch (raw.ToLowerInvariant())
            {
                case "true":
                case "1":
                case "yes":
                case "y":
                case "có":
                case "co":
                    return true;
                case "false":
                case "0":
                case "no":
                case "n":
                case "không":
                case "khong":
                    return false;
                default:
                    errors.Add(new ExcelRowError
                    {
                        RowNumber = RowNumber,
                        ColumnName = columnName,
                        Message = $"{label} phải là giá trị đúng/sai (true/false, 1/0, có/không).",
                        RawValue = raw
                    });
                    return defaultValue;
            }
        }

        public DateTime? GetDateTime(
            string columnName,
            ICollection<ExcelRowError> errors,
            bool required = false,
            string? displayName = null)
        {
            var label = displayName ?? columnName;
            var raw = GetString(columnName);

            if (raw == null)
            {
                if (required)
                {
                    errors.Add(new ExcelRowError
                    {
                        RowNumber = RowNumber,
                        ColumnName = columnName,
                        Message = $"{label} là bắt buộc."
                    });
                }
                return null;
            }

            if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) ||
                DateTime.TryParse(raw, new CultureInfo("vi-VN"), DateTimeStyles.None, out parsed))
            {
                return parsed;
            }

            errors.Add(new ExcelRowError
            {
                RowNumber = RowNumber,
                ColumnName = columnName,
                Message = $"{label} phải là ngày giờ hợp lệ.",
                RawValue = raw
            });
            return null;
        }
    }
}
