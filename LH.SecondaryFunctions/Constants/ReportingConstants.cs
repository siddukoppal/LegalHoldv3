using System.Collections.Generic;

namespace LH.SecondaryFunctions.Constants
{
    internal static class ReportingConstants
    {
        public static class SP
        {
            public const string ReportFilesLibraryName = "LH Reports";
            public const string StartDateReportField = "LH_StartDate";
            public const string EndDateReportField = "LH_EndDate";
            public const string UPNReportField = "LH_UPN";
        }

        public static class Excel
        {
            public const string MoversTableName = "Movers";
            public const string LeaversTableName = "Leavers";
        }

        public static class Map
        {
            internal static class UserTrackingsExcel
            {
                public const string UserPrincipalName = "User Principal Name";
                public const string ExchangeMailboxOnHold = "Exchange mailbox on hold";
                public const string SPSiteURLs = "SharePoint site URLs";
                public const string OneDriveOnHold = "OneDrive on hold";
                //public const string TeamsPrivateSiteOnHold = "Teams Private Site on hold";
                public const string TeamsOnHold = "Teams on hold";
                public const string UserCaseCreatedDate = "User case created date";
                public const string AdvancedCaseCreatedDate = "Advanced case created date (covered by E5 licence)";
                public const string UserCaseClosedDate = "User case closed date";
            }

            internal static class UserTrackingsProperties
            {
                public const string UserPrincipalName = "UserPrincipalName";
                public const string ExchangeMailboxOnHold = "ExchangeMailboxOnHold";
                public const string SPSiteURLs = "SPSiteURLs";
                public const string OneDriveOnHold = "OneDriveOnHold";
                //public const string TeamsPrivateSiteOnHold = "TeamsPrivateSiteOnHold";
                public const string TeamsOnHold = "TeamsOnHold";
                public const string UserCaseCreatedDate = "UserCaseCreatedDate";
                public const string AdvancedCaseCreatedDate = "AdvancedCaseCreatedDate";
                public const string UserCaseClosedDate = "UserCaseClosedDate";
            }

            public static Dictionary<string, string> UserTrackings = new Dictionary<string, string>
            {
                {UserTrackingsExcel.UserPrincipalName, UserTrackingsProperties.UserPrincipalName },
                {UserTrackingsExcel.ExchangeMailboxOnHold,  UserTrackingsProperties.ExchangeMailboxOnHold},
                {UserTrackingsExcel.SPSiteURLs, UserTrackingsProperties.SPSiteURLs },
                {UserTrackingsExcel.OneDriveOnHold,  UserTrackingsProperties.OneDriveOnHold},
                //{UserTrackingsExcel.TeamsPrivateSiteOnHold,  UserTrackingsProperties.TeamsPrivateSiteOnHold},
                {UserTrackingsExcel.TeamsOnHold,  UserTrackingsProperties.TeamsOnHold},
                {UserTrackingsExcel.UserCaseCreatedDate, UserTrackingsProperties.UserCaseCreatedDate },
                {UserTrackingsExcel.AdvancedCaseCreatedDate,  UserTrackingsProperties.AdvancedCaseCreatedDate},
                {UserTrackingsExcel.UserCaseClosedDate, UserTrackingsProperties.UserCaseClosedDate }
            };
        }
    }
}
