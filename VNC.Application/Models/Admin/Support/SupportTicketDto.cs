namespace VNC.Application.Models.Admin.Support
{
    public class SupportTicketDto
    {
        public int TicketId { get; set; }
        public string TicketCode { get; set; } = null!;
        public int? CustomerId { get; set; }
        public int? StaffId { get; set; }
        public string? StaffName { get; set; }
        public string SenderName { get; set; } = null!;
        public string? SenderEmail { get; set; }
        public string? SenderPhone { get; set; }
        public string Subject { get; set; } = null!;
        public string Category { get; set; } = null!;
        public string Priority { get; set; } = null!;
        public string Status { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public DateTime? ResolvedAt { get; set; }
    }

    public class SupportTicketDetailDto : SupportTicketDto
    {
        public string Message { get; set; } = null!;
        public string? AdminReply { get; set; }
    }
}
