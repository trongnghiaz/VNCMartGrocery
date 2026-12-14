using VNC.Application.Models;
using VNC.Application.Models.Admin.Support;

namespace VNC.Application.Interfaces
{
    public interface ISupportService
    {
        Task<PagedResult<SupportTicketDto>> GetTicketsAsync(GetSupportTicketsRequest request);
        Task<SupportTicketDetailDto?> GetTicketByIdAsync(int ticketId);
        Task<SupportTicketDetailDto> CreateTicketAsync(CreateSupportTicketRequest request, int? customerId = null);
        Task<bool> ReplyTicketAsync(int ticketId, ReplySupportTicketRequest request, int? staffId);
        Task<bool> UpdateTicketStatusAsync(int ticketId, string status);
    }
}
