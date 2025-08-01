using LH.Functions.Models;

using System.Collections.Generic;
using System.Threading.Tasks;
namespace LH.Functions
{
    internal interface IUserNotificationService
    {
        /// <summary>
        /// Sends the notification email about generic error (Compliance processing)
        /// </summary>
        /// <param name="text">Step</param>
        /// <param name="exceptionMessage">Exception message</param>
        /// <returns></returns>
        /// 
        Task SendGenericError(string text, string exceptionMessage);

        /// <summary>
        /// Sends the notification email about invalid users for tracking
        /// </summary>
        /// <param name="user">Affected user info</param>
        /// <returns></returns>
        Task SendInvalidUsersNotification(List<InvalidUserTracking> invalidTrackRequests);
        Task SendUnderlicensedUsersNotification(List<ValidUserTracking> invalidTrackRequests);
        Task SendActivationReport(int totalUserTrackings, List<UserTrackingProcessingResult> operationsList);
        Task SendUpdateReport(int totalUserTrackings, List<UserTrackingProcessingResult> operationsList);
        Task SendFailedUserTrackingOperationNotification(string userPrincipalName, string reason);     

        Task SendFunctionCrashedNotification(string functionName);
    }
}