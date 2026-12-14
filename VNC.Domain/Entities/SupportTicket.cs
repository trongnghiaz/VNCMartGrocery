using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VNC.Domain.Entities
{
    [Table("SupportTickets")]
    public class SupportTicket
    {
        [Key]
        public int TicketId { get; set; }

        [Required]
        [StringLength(50)]
        public string TicketCode { get; set; } = null!;

        public int? CustomerId { get; set; }

        public int? StaffId { get; set; }

        [Required]
        [StringLength(100)]
        public string SenderName { get; set; } = null!;

        [StringLength(100)]
        [EmailAddress]
        public string? SenderEmail { get; set; }

        [StringLength(20)]
        public string? SenderPhone { get; set; }

        [Required]
        [StringLength(200)]
        public string Subject { get; set; } = null!;

        [Required]
        public string Message { get; set; } = null!;

        [Required]
        [StringLength(50)]
        public string Category { get; set; } = "Other";

        [Required]
        [StringLength(20)]
        public string Priority { get; set; } = "Normal";

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Open";

        public string? AdminReply { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }

        public DateTime? ResolvedAt { get; set; }

        [ForeignKey(nameof(CustomerId))]
        public virtual Customer? Customer { get; set; }

        [ForeignKey(nameof(StaffId))]
        public virtual Staff? Staff { get; set; }
    }
}
