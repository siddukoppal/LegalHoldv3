using LH.Data.Models.DTO;
using System.Collections.Generic;

namespace LH.Data
{
    public interface IUserTrackingDataParser
    {
         List<ITrackingReportData> ParseToTrackingReportData(List<IUserTrackingData> userTrackingData);
    }
}
