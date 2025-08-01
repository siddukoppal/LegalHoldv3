using System;

namespace LH.Data
{
    public interface ITrackingReportData
    {
        string UserPrincipalName { get; set; }

        bool ExchangeMailboxOnHold { get; set; }

        string SPSiteURLs { get; set; }

        bool OneDriveOnHold { get; set; }

        string TeamsPrivateSiteOnHold { get; set; }

        string TeamsOnHold { get; set; }

        DateTime? UserCaseCreatedDate { get; set; }

        DateTime? AdvancedCaseCreatedDate { get; set; }

        DateTime? UserCaseClosedDate { get; set; }
    }
}
