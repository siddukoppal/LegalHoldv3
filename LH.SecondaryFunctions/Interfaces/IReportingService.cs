using System;

namespace LH.SecondaryFunctions
{
    internal interface IReportingService
    {
        string CreateReport(DateTime startDate, DateTime endDate);

        string CreateReport(string UPN);
    }
}
