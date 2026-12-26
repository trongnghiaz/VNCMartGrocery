using ClosedXML.Excel;
using VNC.Application.Interfaces.Excel;
using VNC.Application.Models.Excel;

namespace VNC.Infrastructure.Services
{
    public class ClosedXmlTemplateWriter : IExcelTemplateWriter
    {
        public byte[] GenerateTemplate(ExcelTemplateDefinition definition)
        {
            ArgumentNullException.ThrowIfNull(definition);

            if (definition.Columns.Count == 0)
            {
                throw new InvalidOperationException("Cấu hình file Excel mẫu chưa khai báo cột nào.");
            }

            using var workbook = new XLWorkbook();

            var dataSheetName = string.IsNullOrWhiteSpace(definition.SheetName)
                ? "ImportTemplate"
                : definition.SheetName.Trim();

            var dataSheet = workbook.Worksheets.Add(dataSheetName);
            BuildDataSheet(dataSheet, definition.Columns);

            var guideSheet = workbook.Worksheets.Add("HuongDan");
            BuildGuideSheet(guideSheet, definition.Columns);

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        private static void BuildDataSheet(IXLWorksheet sheet, List<ExcelTemplateColumn> columns)
        {
            for (var i = 0; i < columns.Count; i++)
            {
                var colIndex = i + 1;
                var column = columns[i];

                var headerCell = sheet.Cell(1, colIndex);
                headerCell.Value = column.Header;
                headerCell.Style.Font.Bold = true;
                headerCell.Style.Font.FontColor = XLColor.White;
                headerCell.Style.Fill.BackgroundColor = column.Required
                    ? XLColor.FromHtml("#1E6B52")
                    : XLColor.FromHtml("#4A6B82");
                headerCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                headerCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

                if (!string.IsNullOrWhiteSpace(column.Description))
                {
                    var notePrefix = column.Required ? "[Bắt buộc] " : "[Tùy chọn] ";
                    var comment = headerCell.CreateComment();
                    comment.AddText($"{notePrefix}{column.Description}");
                }

                if (!string.IsNullOrWhiteSpace(column.ExampleValue))
                {
                    var exampleCell = sheet.Cell(2, colIndex);
                    exampleCell.Value = column.ExampleValue;
                    exampleCell.Style.Font.Italic = true;
                    exampleCell.Style.Font.FontColor = XLColor.FromHtml("#555555");
                }
            }

            sheet.Row(1).Height = 26;
            sheet.SheetView.FreezeRows(1);
            sheet.Columns().AdjustToContents(1, 2);

            foreach (var col in sheet.ColumnsUsed())
            {
                if (col.Width < 16) col.Width = 16;
                if (col.Width > 45) col.Width = 45;
            }
        }

        private static void BuildGuideSheet(IXLWorksheet sheet, List<ExcelTemplateColumn> columns)
        {
            var guideHeaders = new[] { "Tên cột", "Bắt buộc", "Mô tả & Định dạng", "Ví dụ" };

            for (var i = 0; i < guideHeaders.Length; i++)
            {
                var cell = sheet.Cell(1, i + 1);
                cell.Value = guideHeaders[i];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#2F5597");
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            }

            for (var i = 0; i < columns.Count; i++)
            {
                var row = i + 2;
                var column = columns[i];

                sheet.Cell(row, 1).Value = column.Header;
                sheet.Cell(row, 1).Style.Font.Bold = true;

                sheet.Cell(row, 2).Value = column.Required ? "Có" : "Không";
                sheet.Cell(row, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                if (column.Required)
                {
                    sheet.Cell(row, 2).Style.Font.FontColor = XLColor.FromHtml("#C00000");
                    sheet.Cell(row, 2).Style.Font.Bold = true;
                }

                sheet.Cell(row, 3).Value = column.Description;
                sheet.Cell(row, 3).Style.Alignment.WrapText = true;

                sheet.Cell(row, 4).Value = column.ExampleValue ?? string.Empty;
            }

            sheet.Row(1).Height = 24;
            sheet.SheetView.FreezeRows(1);
            sheet.Columns().AdjustToContents();

            if (sheet.Column(3).Width > 60)
            {
                sheet.Column(3).Width = 60;
            }
        }
    }
}
