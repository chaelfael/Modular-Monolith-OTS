using Modules.ORDER.Dtos;
using Modules.Shared.Dto;

namespace Modules.ORDER.Interface
{
    public interface IOrderTrService
    {
        Task<string> PlaceOrder(ReqPlaceOrderObj reqPlaceOrderObj);
        Task<string> AddOrderDetails(AfterOrderInitiatedEventObj reqPlaceOrderObj, string orderNo);
        Task<string> ExpireOrder(ExpireCancelOrderPayload expireData);
        Task<string> CancelOrder(ExpireCancelOrderPayload expireData);
        Task<string> OrderPayment(ReqOrderPaymentObj reqObj);
    }
}