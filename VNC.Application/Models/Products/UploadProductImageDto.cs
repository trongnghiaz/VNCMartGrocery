namespace VNC.Application.Models.Products
{
    public class UploadProductImageDto
    {
        public string Url { get; set; } = string.Empty;
        public string RelativeUrl { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public long Size { get; set; }
    }
}
