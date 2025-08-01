using GraphAPI;
using LH.Data.Models.DTO;

using System;
using System.Collections.Generic;
using System.Linq;

namespace LH.Data
{
    public class UserTrackingDataParser : IUserTrackingDataParser
    {
        private readonly ITrackingStatuses statuses;
        private readonly IGraphAppOnlyGroupsService graphAppOnlyGroupsService;

        public UserTrackingDataParser(ITrackingStatuses trackingStatuses, IGraphAppOnlyGroupsService graphAppOnlyGroupsService)
        {
            this.statuses = trackingStatuses;
            this.graphAppOnlyGroupsService = graphAppOnlyGroupsService;
        }

        public List<ITrackingReportData> ParseToTrackingReportData(List<IUserTrackingData> userTrackingData)
        {
            return userTrackingData.Select(e => ParseToTrackingReportData(e)).ToList();
        }

        private ITrackingReportData ParseToTrackingReportData(IUserTrackingData userTrackingData)
        {
            var reportData = new TrackingReportData
            {
                UserPrincipalName = userTrackingData.UserPrincipalName,
                ExchangeMailboxOnHold = (userTrackingData.LitigationHoldEnableDateTime.HasValue || userTrackingData.ComplianceCaseFirstApplyTime.HasValue) && userTrackingData.Status != this.statuses.Closed,
                SPSiteURLs = string.Join("; ", userTrackingData.ComplianceResources?.SitesUrls ?? new List<string>()),
                OneDriveOnHold = userTrackingData.ComplianceCaseFirstApplyTime != null && userTrackingData.Status != this.statuses.Closed,
                TeamsOnHold = this.GetTeamsOnHold(userTrackingData),
                UserCaseCreatedDate = userTrackingData.LitigationHoldEnableDateTime.HasValue ? userTrackingData.LitigationHoldEnableDateTime : userTrackingData.ComplianceCaseFirstApplyTime,
                AdvancedCaseCreatedDate = userTrackingData.ComplianceCaseFirstApplyTime,
                UserCaseClosedDate = userTrackingData.ComplianceCaseClosedDateTime
            };

            return reportData;
        }

        private string GetTeamsOnHold(IUserTrackingData userTrackingData)
        {
            var teams = userTrackingData.ComplianceResources?.Mailboxes?.Select(mail =>
            {
                var index = mail.IndexOf('@');
                return mail.Substring(0, index);
            }) ?? new List<string>();

            var siteNames = userTrackingData.ComplianceResources?.SitesUrls?.Where(url => url.Contains("sites/")).Select(url =>
            {
                var startIndex = url.IndexOf("sites/");
                var temp = url.Substring(startIndex + "sites/".Length);
                return temp.ToLowerInvariant();
            }) ?? new List<string>();

            List<string> teamsOnHold = new List<string>();

            foreach (string mailbox in teams)
            {
                if (siteNames.Contains(mailbox.ToLowerInvariant())) teamsOnHold.Add(mailbox);
            }

            string result = $"{string.Join("; ", teamsOnHold)}";
            return result;
        }

        private string GetMailPrefix(string UPN)
        {
            try
            {
                var index = UPN.IndexOf('@');
                return UPN.Remove(index + 1);
            }
            catch (Exception e)
            {
                throw new Exception("Wrong UPN. UPN ends with '@' symbol", e);
            }
        }
    }
}
