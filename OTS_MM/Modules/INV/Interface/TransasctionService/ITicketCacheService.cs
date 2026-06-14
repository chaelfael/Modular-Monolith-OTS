using Modules.INV.DTO;

namespace Modules.INV.Interface{
 public interface ITicketCacheService
    {
        Task InitializeTicketsAsync(string ticketCode, int totalStock);
        Task<bool> TryReserveTicketAsync(string ticketCode, int quantity);
        Task ReturnTicketAsync(string ticketCode, int quantity); // NEW: The Healing Command
    }
}