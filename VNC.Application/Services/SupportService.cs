using Microsoft.EntityFrameworkCore;
using VNC.Application.Interfaces;
using VNC.Application.Models;
using VNC.Application.Models.Admin.Support;
using VNC.Domain.Entities;

namespace VNC.Application.Services
{
    public class SupportService : ISupportService
    {
        private static readonly HashSet<string> AllowedStatuses = new(StringComparer.OrdinalIgnoreCase)
        {
            "Open", "InProgress", "Resolved", "Closed"
        };

        private static readonly HashSet<string> AllowedPriorities = new(StringComparer.OrdinalIgnoreCase)
        {
            "Low", "Normal", "High", "Urgent"
        };

        private readonly IAppDbContext _context;

        public SupportService(IAppDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<SupportTicketDto>> GetTicketsAsync(GetSupportTicketsRequest request)
        {
            request.PageNumber = Math.Max(1, request.PageNumber);
            request.PageSize = Math.Clamp(request.PageSize, 1, 100);

            var query = _context.SupportTickets
                .Include(t => t.Staff)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.Trim().ToLower();
                query = query.Where(t =>
                    t.TicketCode.ToLower().Contains(term)
                    || t.Subject.ToLower().Contains(term)
                    || t.SenderName.ToLower().Contains(term)
                    || (t.SenderEmail != null && t.SenderEmail.ToLower().Contains(term))
                    || (t.SenderPhone != null && t.SenderPhone.ToLower().Contains(term)));
            }

            if (!string.IsNullOrWhiteSpace(request.Status))
            {
                var status = request.Status.Trim().ToLower();
                query = query.Where(t => t.Status.ToLower() == status);
            }

            if (!string.IsNullOrWhiteSpace(request.Priority))
            {
                var priority = request.Priority.Trim().ToLower();
                query = query.Where(t => t.Priority.ToLower() == priority);
            }

            if (!string.IsNullOrWhiteSpace(request.Category))
            {
                var category = request.Category.Trim().ToLower();
                query = query.Where(t => t.Category.ToLower() == category);
            }

            var items = query
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => new SupportTicketDto
                {
                    TicketId = t.TicketId,
                    TicketCode = t.TicketCode,
                    CustomerId = t.CustomerId,
                    StaffId = t.StaffId,
                    StaffName = t.Staff != null ? t.Staff.FullName : null,
                    SenderName = t.SenderName,
                    SenderEmail = t.SenderEmail,
                    SenderPhone = t.SenderPhone,
                    Subject = t.Subject,
                    Category = t.Category,
                    Priority = t.Priority,
                    Status = t.Status,
                    CreatedAt = t.CreatedAt,
                    UpdatedAt = t.UpdatedAt,
                    ResolvedAt = t.ResolvedAt
                });

            return await PagedResult<SupportTicketDto>.CreateAsync(items, request.PageNumber, request.PageSize);
        }

        public async Task<SupportTicketDetailDto?> GetTicketByIdAsync(int ticketId)
        {
            return await _context.SupportTickets
                .Include(t => t.Staff)
                .Where(t => t.TicketId == ticketId)
                .Select(t => new SupportTicketDetailDto
                {
                    TicketId = t.TicketId,
                    TicketCode = t.TicketCode,
                    CustomerId = t.CustomerId,
                    StaffId = t.StaffId,
                    StaffName = t.Staff != null ? t.Staff.FullName : null,
                    SenderName = t.SenderName,
                    SenderEmail = t.SenderEmail,
                    SenderPhone = t.SenderPhone,
                    Subject = t.Subject,
                    Message = t.Message,
                    Category = t.Category,
                    Priority = t.Priority,
                    Status = t.Status,
                    AdminReply = t.AdminReply,
                    CreatedAt = t.CreatedAt,
                    UpdatedAt = t.UpdatedAt,
                    ResolvedAt = t.ResolvedAt
                })
                .FirstOrDefaultAsync();
        }

        public async Task<SupportTicketDetailDto> CreateTicketAsync(CreateSupportTicketRequest request, int? customerId = null)
        {
            var priority = NormalizeOrValidate(request.Priority, AllowedPriorities, "Normal", "Mức độ ưu tiên không hợp lệ (Low, Normal, High, Urgent).");
            var now = DateTime.Now;
            var ticketCode = $"SUP-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

            var ticket = new SupportTicket
            {
                TicketCode = ticketCode,
                CustomerId = customerId,
                SenderName = request.SenderName.Trim(),
                SenderEmail = string.IsNullOrWhiteSpace(request.SenderEmail) ? null : request.SenderEmail.Trim(),
                SenderPhone = string.IsNullOrWhiteSpace(request.SenderPhone) ? null : request.SenderPhone.Trim(),
                Subject = request.Subject.Trim(),
                Message = request.Message.Trim(),
                Category = string.IsNullOrWhiteSpace(request.Category) ? "Other" : request.Category.Trim(),
                Priority = priority,
                Status = "Open",
                CreatedAt = now
            };

            _context.SupportTickets.Add(ticket);
            await _context.SaveChangesAsync();

            _context.AdminNotifications.Add(new AdminNotification
            {
                Title = $"Yêu cầu hỗ trợ mới {ticket.TicketCode}",
                Message = $"{ticket.SenderName}: {ticket.Subject}",
                Type = "support",
                ReferenceId = ticket.TicketId,
                SourceKey = $"support:{ticket.TicketId}",
                IsRead = false,
                CreatedAt = now
            });
            await _context.SaveChangesAsync();

            return (await GetTicketByIdAsync(ticket.TicketId))!;
        }

        public async Task<bool> ReplyTicketAsync(int ticketId, ReplySupportTicketRequest request, int? staffId)
        {
            var ticket = await _context.SupportTickets.FirstOrDefaultAsync(t => t.TicketId == ticketId);
            if (ticket == null)
            {
                return false;
            }

            var status = NormalizeOrValidate(request.Status, AllowedStatuses, "Resolved", "Trạng thái không hợp lệ (Open, InProgress, Resolved, Closed).");
            var now = DateTime.Now;

            ticket.AdminReply = request.AdminReply.Trim();
            ticket.Status = status;
            ticket.StaffId = staffId;
            ticket.UpdatedAt = now;
            if (status is "Resolved" or "Closed")
            {
                ticket.ResolvedAt ??= now;
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateTicketStatusAsync(int ticketId, string status)
        {
            var ticket = await _context.SupportTickets.FirstOrDefaultAsync(t => t.TicketId == ticketId);
            if (ticket == null)
            {
                return false;
            }

            var normalizedStatus = NormalizeOrValidate(status, AllowedStatuses, "Open", "Trạng thái không hợp lệ (Open, InProgress, Resolved, Closed).");
            var now = DateTime.Now;

            ticket.Status = normalizedStatus;
            ticket.UpdatedAt = now;
            if (normalizedStatus is "Resolved" or "Closed")
            {
                ticket.ResolvedAt ??= now;
            }
            else
            {
                ticket.ResolvedAt = null;
            }

            await _context.SaveChangesAsync();
            return true;
        }

        private static string NormalizeOrValidate(string? value, HashSet<string> allowed, string defaultValue, string errorMessage)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return defaultValue;
            }

            var match = allowed.FirstOrDefault(a => string.Equals(a, value.Trim(), StringComparison.OrdinalIgnoreCase));
            if (match == null)
            {
                throw new ArgumentException(errorMessage);
            }

            return match;
        }
    }
}
