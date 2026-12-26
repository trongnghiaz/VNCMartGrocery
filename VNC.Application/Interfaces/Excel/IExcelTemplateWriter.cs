using VNC.Application.Models.Excel;

namespace VNC.Application.Interfaces.Excel
{
    public interface IExcelTemplateWriter
    {
        byte[] GenerateTemplate(ExcelTemplateDefinition definition);
    }
}
