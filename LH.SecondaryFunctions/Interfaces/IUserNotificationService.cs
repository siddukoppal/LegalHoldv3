using LH.SecondaryFunctions.Models;

using System.Collections.Generic;
using System.Threading.Tasks;
namespace LH.SecondaryFunctions
{
    internal interface IUserNotificationService
    {

        Task SendReportCreatedNotification(string mail, ReportRequest reportRequest, string reportLink);

        Task SendFunctionCrashedNotification(string functionName);
    }
}