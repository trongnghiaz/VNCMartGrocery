

namespace VNC.Application.Models
{
    public class AppSettings
    {
        public JwtSettings JwtSettings { get; set; } = new();
        public VietQRSettings VietQRSettings { get; set; } = new();
        public OtpSettings OtpSettings { get; set; } = new();
        public StoreInfoSettings StoreInfoSettings { get; set; } = new();
    }

    public class JwtSettings
    {
        public string SecretKey { get; set; } = string.Empty;
        public string Issuer { get; set; } = string.Empty;
        public string Audience { get; set; } = string.Empty;
        public int ExpiryInMinutes { get; set; }
    }
    public class VietQRSettings
    {
        public string BankBin { get; set; } = string.Empty;
        public string AccountNumber { get; set; } = string.Empty;
        public string AccountName { get; set; } = string.Empty;
        public string Template { get; set; } = "compact2";
        public string QrUrlTemplate { get; set; } = string.Empty; // 🔥 BỔ SUNG THUỘC TÍNH MỚI
    }

    public class OtpSettings
    {
        public int ExpiryMinutes { get; set; } = 5;
        public bool ExposeCodeInResponse { get; set; } = false;
    }

    public class StoreInfoSettings
    {
        public string StoreName { get; set; } = "VNC Mart";
        public string Hotline { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FacebookUrl { get; set; } = string.Empty;
        public string ZaloUrl { get; set; } = string.Empty;
        public List<StoreBranchSettings> Branches { get; set; } = new();
    }

    public class StoreBranchSettings
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string OpeningHours { get; set; } = string.Empty;
    }
}
