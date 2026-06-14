using Modules.ORDER.Dtos;

namespace Modules.ORDER.Interface
{
    public interface IOrderTrObService
    {
      Task<ResOrderByOrderNoObj> GetOrderByOrderNo (string orderNo);
    }
}