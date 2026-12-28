using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using VNC.Application.Interfaces;
using VNC.Application.Interfaces.Excel;
using VNC.Application.Models.Excel;
using VNC.Application.Models.Products;
using VNC.Domain.Entities;

namespace VNC.Application.Services.Excel.Handlers
{
    public class ProductImportHandler : IExcelImportHandler<ProductImportRow>
    {
        private static readonly string[] _requiredColumns =
        {
            nameof(ProductImportRow.ProductCode),
            nameof(ProductImportRow.ProductName),
            nameof(ProductImportRow.Price)
        };

        private readonly IAppDbContext _context;

        private Dictionary<int, Category> _categoriesById = new();
        private Dictionary<string, Category> _categoriesByNameOrSlug = new(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, Product> _existingProductsByCode = new(StringComparer.OrdinalIgnoreCase);
        private HashSet<string> _seenProductCodes = new(StringComparer.OrdinalIgnoreCase);

        public ProductImportHandler(IAppDbContext context)
        {
            _context = context;
        }

        public IReadOnlyList<string> RequiredColumns => _requiredColumns;

        public ExcelTemplateDefinition GetTemplateDefinition()
        {
            return new ExcelTemplateDefinition
            {
                SheetName = "Products",
                FileName = "product-import-template.xlsx",
                Columns = new List<ExcelTemplateColumn>
                {
                    new()
                    {
                        Header = nameof(ProductImportRow.ProductCode),
                        Required = true,
                        Description = "Mã sản phẩm duy nhất (tối đa 50 ký tự). Nếu trùng mã đã có trong hệ thống sẽ tự động cập nhật.",
                        ExampleValue = "SP001"
                    },
                    new()
                    {
                        Header = nameof(ProductImportRow.ProductName),
                        Required = true,
                        Description = "Tên sản phẩm (tối đa 200 ký tự).",
                        ExampleValue = "Gạo ST25 Đặc Sản"
                    },
                    new()
                    {
                        Header = nameof(ProductImportRow.Slug),
                        Required = false,
                        Description = "Đường dẫn thân thiện (tối đa 250 ký tự). Bỏ trống sẽ tự tạo từ tên sản phẩm.",
                        ExampleValue = "gao-st25-dac-san"
                    },
                    new()
                    {
                        Header = nameof(ProductImportRow.CategoryId),
                        Required = false,
                        Description = "ID danh mục đã tồn tại trong hệ thống. Bắt buộc nhập CategoryId hoặc CategoryName.",
                        ExampleValue = "1"
                    },
                    new()
                    {
                        Header = nameof(ProductImportRow.CategoryName),
                        Required = false,
                        Description = "Tên hoặc Slug danh mục đã tồn tại (dùng thay thế nếu không nhập CategoryId).",
                        ExampleValue = "Gạo & Ngũ cốc"
                    },
                    new()
                    {
                        Header = nameof(ProductImportRow.Price),
                        Required = true,
                        Description = "Giá bán (>= 0, nhập số không kèm ký tự tiền tệ).",
                        ExampleValue = "185000"
                    },
                    new()
                    {
                        Header = nameof(ProductImportRow.OriginalPrice),
                        Required = false,
                        Description = "Giá gốc (>= Price nếu có nhập).",
                        ExampleValue = "210000"
                    },
                    new()
                    {
                        Header = nameof(ProductImportRow.ImportPrice),
                        Required = false,
                        Description = "Giá nhập mới nhất (>= 0, nhập số không kèm ký tự tiền tệ). Bỏ trống khi cập nhật sẽ giữ nguyên giá nhập cũ.",
                        ExampleValue = "140000"
                    },
                    new()
                    {
                        Header = nameof(ProductImportRow.Unit),
                        Required = false,
                        Description = "Đơn vị tính (tối đa 50 ký tự).",
                        ExampleValue = "Túi 5kg"
                    },
                    new()
                    {
                        Header = nameof(ProductImportRow.StockQuantity),
                        Required = false,
                        Description = "Số lượng tồn kho (số nguyên >= 0, mặc định 0).",
                        ExampleValue = "100"
                    },
                    new()
                    {
                        Header = nameof(ProductImportRow.IsVisible),
                        Required = false,
                        Description = "Trạng thái hiển thị: true/false, 1/0, có/không (mặc định true).",
                        ExampleValue = "true"
                    },
                    new()
                    {
                        Header = nameof(ProductImportRow.ThumbnailUrl),
                        Required = false,
                        Description = "Đường dẫn ảnh đại diện (tối đa 500 ký tự).",
                        ExampleValue = "/uploads/products/gao-st25.jpg"
                    },
                    new()
                    {
                        Header = nameof(ProductImportRow.Tags),
                        Required = false,
                        Description = "Danh sách tag cách nhau bởi dấu phẩy (tối đa 200 ký tự).",
                        ExampleValue = "gao, dac-san, st25"
                    },
                    new()
                    {
                        Header = nameof(ProductImportRow.Description),
                        Required = false,
                        Description = "Mô tả chi tiết sản phẩm.",
                        ExampleValue = "Gạo thơm dẻo ST25 chính gốc Sóc Trăng."
                    },
                    new()
                    {
                        Header = nameof(ProductImportRow.NutritionInfo),
                        Required = false,
                        Description = "Thông tin dinh dưỡng của sản phẩm.",
                        ExampleValue = "Năng lượng: 350 kcal / 100g"
                    }
                }
            };
        }

        public async Task PrepareAsync(
            IReadOnlyList<ExcelRowData> rows,
            CancellationToken cancellationToken = default)
        {
            _seenProductCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var categories = await _context.Categories
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            _categoriesById = categories.ToDictionary(c => c.CategoryId);
            _categoriesByNameOrSlug = new Dictionary<string, Category>(StringComparer.OrdinalIgnoreCase);

            foreach (var category in categories)
            {
                if (!string.IsNullOrWhiteSpace(category.CategoryName))
                {
                    _categoriesByNameOrSlug.TryAdd(category.CategoryName.Trim(), category);
                }

                if (!string.IsNullOrWhiteSpace(category.Slug))
                {
                    _categoriesByNameOrSlug.TryAdd(category.Slug.Trim(), category);
                }
            }

            var codes = rows
                .Select(r => r.GetString(nameof(ProductImportRow.ProductCode)))
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c!.ToLower())
                .Distinct()
                .ToList();

            var existingProducts = await _context.Products
                .Where(p => codes.Contains(p.ProductCode.ToLower()))
                .ToListAsync(cancellationToken);

            _existingProductsByCode = existingProducts
                .GroupBy(p => p.ProductCode.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        }

        public ProductImportRow? Map(ExcelRowData row, ICollection<ExcelRowError> errors)
        {
            var productCode = row.GetRequiredString(
                nameof(ProductImportRow.ProductCode), errors, maxLength: 50, displayName: "Mã sản phẩm");

            var productName = row.GetRequiredString(
                nameof(ProductImportRow.ProductName), errors, maxLength: 200, displayName: "Tên sản phẩm");

            var slug = row.GetString(nameof(ProductImportRow.Slug));
            if (string.IsNullOrWhiteSpace(slug) && !string.IsNullOrWhiteSpace(productName))
            {
                slug = GenerateSlug(productName);
            }

            if (slug != null && slug.Length > 250)
            {
                errors.Add(new ExcelRowError
                {
                    RowNumber = row.RowNumber,
                    ColumnName = nameof(ProductImportRow.Slug),
                    Message = "Slug không được vượt quá 250 ký tự.",
                    RawValue = slug
                });
            }

            var categoryId = row.GetNullableInt(nameof(ProductImportRow.CategoryId), errors, displayName: "Mã danh mục");
            var categoryName = row.GetFirstAvailableString(nameof(ProductImportRow.CategoryName), "Category", "CategorySlug");

            var price = row.GetDecimal(nameof(ProductImportRow.Price), errors, required: true, displayName: "Giá bán");
            var originalPrice = row.GetNullableDecimal(nameof(ProductImportRow.OriginalPrice), errors, displayName: "Giá gốc");
            var importPrice = row.GetNullableDecimal(nameof(ProductImportRow.ImportPrice), errors, displayName: "Giá nhập");
            var stockQuantity = row.GetInt(nameof(ProductImportRow.StockQuantity), errors, required: false, defaultValue: 0, displayName: "Tồn kho");
            var isVisible = row.GetBool(nameof(ProductImportRow.IsVisible), errors, defaultValue: true, displayName: "Hiển thị");

            var thumbnailUrl = row.GetString(nameof(ProductImportRow.ThumbnailUrl));
            ValidateMaxLength(row.RowNumber, nameof(ProductImportRow.ThumbnailUrl), thumbnailUrl, 500, "Đường dẫn ảnh", errors);

            var unit = row.GetString(nameof(ProductImportRow.Unit));
            ValidateMaxLength(row.RowNumber, nameof(ProductImportRow.Unit), unit, 50, "Đơn vị tính", errors);

            var tags = row.GetString(nameof(ProductImportRow.Tags));
            ValidateMaxLength(row.RowNumber, nameof(ProductImportRow.Tags), tags, 200, "Tags", errors);

            if (errors.Count > 0)
            {
                return null;
            }

            return new ProductImportRow
            {
                ProductCode = productCode!,
                ProductName = productName!,
                Slug = slug ?? string.Empty,
                CategoryId = categoryId,
                CategoryName = categoryName,
                Price = price,
                OriginalPrice = originalPrice,
                ImportPrice = importPrice,
                Description = row.GetString(nameof(ProductImportRow.Description)),
                ThumbnailUrl = thumbnailUrl,
                Unit = unit,
                NutritionInfo = row.GetString(nameof(ProductImportRow.NutritionInfo)),
                Tags = tags,
                StockQuantity = stockQuantity,
                IsVisible = isVisible
            };
        }

        public Task ValidateAsync(
            ProductImportRow item,
            int rowNumber,
            ICollection<ExcelRowError> errors,
            CancellationToken cancellationToken = default)
        {
            if (!_seenProductCodes.Add(item.ProductCode))
            {
                errors.Add(new ExcelRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = nameof(ProductImportRow.ProductCode),
                    Message = $"Mã sản phẩm '{item.ProductCode}' bị trùng lặp trong file Excel.",
                    RawValue = item.ProductCode
                });
            }

            var resolvedCategoryId = ResolveCategoryId(item);
            if (!resolvedCategoryId.HasValue)
            {
                var rawValue = item.CategoryId?.ToString() ?? item.CategoryName;
                var message = string.IsNullOrWhiteSpace(rawValue)
                    ? "Vui lòng cung cấp CategoryId hoặc CategoryName."
                    : $"Danh mục '{rawValue}' không tồn tại trong hệ thống.";

                errors.Add(new ExcelRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = item.CategoryId.HasValue ? nameof(ProductImportRow.CategoryId) : nameof(ProductImportRow.CategoryName),
                    Message = message,
                    RawValue = rawValue
                });
            }
            else
            {
                item.CategoryId = resolvedCategoryId.Value;
            }

            if (string.IsNullOrWhiteSpace(item.Slug))
            {
                errors.Add(new ExcelRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = nameof(ProductImportRow.Slug),
                    Message = "Slug là bắt buộc hoặc không thể tự tạo từ tên sản phẩm.",
                    RawValue = item.ProductName
                });
            }

            if (item.Price < 0)
            {
                errors.Add(new ExcelRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = nameof(ProductImportRow.Price),
                    Message = "Giá bán phải lớn hơn hoặc bằng 0.",
                    RawValue = item.Price.ToString(CultureInfo.InvariantCulture)
                });
            }

            if (item.OriginalPrice.HasValue)
            {
                if (item.OriginalPrice.Value < 0)
                {
                    errors.Add(new ExcelRowError
                    {
                        RowNumber = rowNumber,
                        ColumnName = nameof(ProductImportRow.OriginalPrice),
                        Message = "Giá gốc phải lớn hơn hoặc bằng 0.",
                        RawValue = item.OriginalPrice.Value.ToString(CultureInfo.InvariantCulture)
                    });
                }
                else if (item.OriginalPrice.Value < item.Price)
                {
                    errors.Add(new ExcelRowError
                    {
                        RowNumber = rowNumber,
                        ColumnName = nameof(ProductImportRow.OriginalPrice),
                        Message = "Giá gốc không được nhỏ hơn giá bán.",
                        RawValue = item.OriginalPrice.Value.ToString(CultureInfo.InvariantCulture)
                    });
                }
            }

            if (item.ImportPrice.HasValue && item.ImportPrice.Value < 0)
            {
                errors.Add(new ExcelRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = nameof(ProductImportRow.ImportPrice),
                    Message = "Giá nhập phải lớn hơn hoặc bằng 0.",
                    RawValue = item.ImportPrice.Value.ToString(CultureInfo.InvariantCulture)
                });
            }

            if (item.StockQuantity < 0)
            {
                errors.Add(new ExcelRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = nameof(ProductImportRow.StockQuantity),
                    Message = "Tồn kho phải lớn hơn hoặc bằng 0.",
                    RawValue = item.StockQuantity.ToString(CultureInfo.InvariantCulture)
                });
            }

            return Task.CompletedTask;
        }

        public Task<ExcelImportRowOutcome> ProcessAsync(
            ProductImportRow item,
            int rowNumber,
            CancellationToken cancellationToken = default)
        {
            if (_existingProductsByCode.TryGetValue(item.ProductCode, out var existing))
            {
                existing.ProductName = item.ProductName;
                existing.Slug = item.Slug;
                existing.CategoryId = item.CategoryId!.Value;
                existing.Price = item.Price;
                existing.OriginalPrice = item.OriginalPrice;
                if (item.ImportPrice.HasValue)
                {
                    existing.ImportPrice = item.ImportPrice.Value;
                }
                existing.Description = item.Description;
                existing.ThumbnailUrl = item.ThumbnailUrl;
                existing.Unit = item.Unit;
                existing.NutritionInfo = item.NutritionInfo;
                existing.Tags = item.Tags;
                existing.StockQuantity = item.StockQuantity;
                existing.IsVisible = item.IsVisible;

                return Task.FromResult(ExcelImportRowOutcome.Updated);
            }

            var product = new Product
            {
                ProductCode = item.ProductCode,
                ProductName = item.ProductName,
                Slug = item.Slug,
                CategoryId = item.CategoryId!.Value,
                Price = item.Price,
                OriginalPrice = item.OriginalPrice,
                ImportPrice = item.ImportPrice ?? 0m,
                Description = item.Description,
                ThumbnailUrl = item.ThumbnailUrl,
                Unit = item.Unit,
                NutritionInfo = item.NutritionInfo,
                Tags = item.Tags,
                StockQuantity = item.StockQuantity,
                IsVisible = item.IsVisible,
                CreatedAt = DateTime.Now
            };

            _context.Products.Add(product);
            _existingProductsByCode[item.ProductCode] = product;

            return Task.FromResult(ExcelImportRowOutcome.Inserted);
        }

        private int? ResolveCategoryId(ProductImportRow item)
        {
            if (item.CategoryId.HasValue && _categoriesById.ContainsKey(item.CategoryId.Value))
            {
                return item.CategoryId.Value;
            }

            if (!string.IsNullOrWhiteSpace(item.CategoryName) &&
                _categoriesByNameOrSlug.TryGetValue(item.CategoryName.Trim(), out var category))
            {
                return category.CategoryId;
            }

            return null;
        }

        private static void ValidateMaxLength(
            int rowNumber,
            string columnName,
            string? value,
            int maxLength,
            string displayName,
            ICollection<ExcelRowError> errors)
        {
            if (value != null && value.Length > maxLength)
            {
                errors.Add(new ExcelRowError
                {
                    RowNumber = rowNumber,
                    ColumnName = columnName,
                    Message = $"{displayName} không được vượt quá {maxLength} ký tự.",
                    RawValue = value
                });
            }
        }

        private static string GenerateSlug(string input)
        {
            var normalized = input
                .Trim()
                .ToLowerInvariant()
                .Replace('đ', 'd')
                .Normalize(NormalizationForm.FormD);

            var sb = new StringBuilder(normalized.Length);
            foreach (var c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(c);
                }
            }

            var withoutDiacritics = sb.ToString().Normalize(NormalizationForm.FormC);
            var slug = Regex.Replace(withoutDiacritics, @"[^a-z0-9]+", "-").Trim('-');
            return slug;
        }
    }
}
