


using Modules.Shared.Dto;

namespace Modules.SCHEDULE.Interface
{
    public interface ISchdlTrService
    {
        Task<string> CreateSchedule(OrderInitiatedEventObj orderInitiatedEventObj);
        Task<string> UpdateScheduleStatus(string orderNo, string newStatus);
    }
}