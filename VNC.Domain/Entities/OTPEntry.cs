
using System.ComponentModel.DataAnnotations;

namespace VNC.Domain.Entities
{
    public class OTPEntry
    {
        public int Id { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;
        public string OTPCode { get; set; } = string.Empty;
        [StringLength(30)]
        public string Purpose { get; set; } = "Login";
        public bool IsUsed { get; set; } = false;
        public DateTime ExpirationTime { get; set; }
    }
}
