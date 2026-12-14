using System.ComponentModel.DataAnnotations;

namespace VNC.Application.Models.Admin.Support
{
    public class CreateSupportTicketRequest
    {
        [Required(ErrorMessage = "Tên người gửi không được để trống.")]
        [StringLength(100)]
        public string SenderName { get; set; } = null!;

        [StringLength(100)]
        [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
        public string? SenderEmail { get; set; }

        [StringLength(20)]
        public string? SenderPhone { get; set; }

        [Required(ErrorMessage = "Tiêu đề không được để trống.")]
        [StringLength(200)]
        public string Subject { get; set; } = null!;

        [Required(ErrorMessage = "Nội dung hỗ trợ không được để trống.")]
        public string Message { get; set; } = null!;

        [StringLength(50)]
        public string Category { get; set; } = "Other";

        [StringLength(20)]
        public string Priority { get; set; } = "Normal";
    }

    public class ReplySupportTicketRequest
    {
        [Required(ErrorMessage = "Nội dung phản hồi không được để trống.")]
        public string AdminReply { get; set; } = null!;

        [StringLength(30)]
        public string Status { get; set; } = "Resolved";
    }

    public class UpdateSupportTicketStatusRequest
    {
        [Required(ErrorMessage = "Trạng thái không được để trống.")]
        [StringLength(30)]
        public string Status { get; set; } = null!;
    }
}
