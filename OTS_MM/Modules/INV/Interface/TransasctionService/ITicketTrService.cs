

using Modules.Shared.Dto;

namespace Modules.INV.Interface
{
    public interface ITicketTrService
    {
        Task<AfterOrderInitiatedEventObj> PlaceTickets(OrderInitiatedEventObj orderInitiatedEventObj);
        Task<string> CancelExpiredOrder(ExpireCancelOrderPayload request);
        Task<string> UpdateTicketPayment(string orderNo);
    }
}