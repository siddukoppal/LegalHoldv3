using System.Threading.Tasks;
using GraphAPI;
using LH.Data;
using LH.Functions.Models;

namespace LH.Functions
{
    /// <summary>
    /// Provides methods for processing stored track requests
    /// </summary>
    internal interface IUserTrackingsProcessingService
    {
        public Task<UserTrackingProcessingResult> ActivateUserTracking(IUserInfo user, IUserTrackingData userTrackingData);
        public Task<UserTrackingProcessingResult> ProcessActiveUserTracking(IUserInfo user, IUserTrackingData userTrackingData);
        public Task<UserTrackingProcessingResult> CloseUserTracking(IUserTrackingData userTrackingData, bool isFromUpdate);
        public Task<UserTrackingProcessingResult> ActivateE3LitigationHold(IUserInfo user, IUserTrackingData userTrackingData);
        public Task FreeUpMemoryByReset();
    }
}
