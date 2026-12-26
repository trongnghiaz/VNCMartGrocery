namespace VNC.Application.Models.Excel
{
    public class ExcelTemplateColumn
    {
        public string Header { get; set; } = string.Empty;
        public bool Required { get; set; }
        public string Description { get; set; } = string.Empty;
        public string? ExampleValue { get; set; }
    }

    public class ExcelTemplateDefinition
    {
        public string SheetName { get; set; } = "ImportTemplate";
        public string FileName { get; set; } = "import-template.xlsx";
        public List<ExcelTemplateColumn> Columns { get; set; } = new();
    }
}
