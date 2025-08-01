using System;

namespace LH.Data.Models.DTO
{
    internal class TrackingReportData : ITrackingReportData
    {
        public string UserPrincipalName { get; set; }

        public bool ExchangeMailboxOnHold { get; set; }

        public string SPSiteURLs { get; set; }

        public bool OneDriveOnHold { get; set; }

        public string TeamsPrivateSiteOnHold { get; set; }

        public string TeamsOnHold { get; set; }

        public DateTime? UserCaseCreatedDate { get; set; }

        public DateTime? AdvancedCaseCreatedDate { get; set; }

        public DateTime? UserCaseClosedDate { get; set; }
    }
}
