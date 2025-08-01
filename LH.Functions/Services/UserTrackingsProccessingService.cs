using System.Threading.Tasks;
using System.Collections.Generic;
using LH.Data;
using LH.Functions.Models;
using System.Linq;
using SharePointAPI;
using GraphAPI;
using Microsoft.Extensions.Options;
using System;
using LH.Shared;

namespace LH.Functions.Services
{
    internal class UserTrackingsProccessingService : IUserTrackingsProcessingService
    {
        private readonly string logPrefix = "USER_TRACKING_PROCESSING";
        private readonly IUserTrackingsDataService usersTrackingDataService;
        private readonly IUserComplianceResourcesAccessService userComplianceResourcesAccessService;
        private readonly ILoggerService<UserTrackingsProccessingService> log;
        private readonly IUserNotificationService userNotificationService;
        private readonly IGraphAppOnlyGroupsService graphAppOnlyGroupsService;
        private readonly IComplianceCaseManagementService complianceCaseManagementService;
        private readonly ISPTenantService sPTenantService;
        private readonly ITrackingStatuses statuses;

        private readonly string complianceCaseMembersGroupId;
        private List<string> complianceCaseMembers = null;

        public UserTrackingsProccessingService(

            IComplianceCaseManagementService complianceCaseManagementService,
            IUserTrackingsDataService usersTrackingDataService,
            IUserComplianceResourcesAccessService userComplianceResourcesAccessService,
            IUserNotificationService userNotificationService,
            IGraphAppOnlyGroupsService graphAppOnlyGroupsService,
            ISPTenantService sPTenantService,
            IOptions<ComplianceManagementSettings> options,
            ITrackingStatuses trackingStatuses,
            ILoggerService<UserTrackingsProccessingService> log)
        {
            this.usersTrackingDataService = usersTrackingDataService;
            this.userComplianceResourcesAccessService = userComplianceResourcesAccessService;
            this.complianceCaseManagementService = complianceCaseManagementService;
            this.log = log;
            this.log.Prefix = logPrefix;
            this.userNotificationService = userNotificationService;
            this.sPTenantService = sPTenantService;
            this.graphAppOnlyGroupsService = graphAppOnlyGroupsService;
            this.complianceCaseMembersGroupId = options.Value.ComplianceAdminsGroup;
            this.statuses = trackingStatuses;
        }

        public async Task FreeUpMemoryByReset()
        {
            await this.complianceCaseManagementService.SendResetRequestThroughBus();
        }

        public async Task<UserTrackingProcessingResult> ActivateUserTracking(IUserInfo user, IUserTrackingData userTrackingData)
        {
            try
            {
                UserResourcesAccessMap withPersonalInfo = await GetUserWithAccessMapAndPersonalInfo(user);

                this.log.LogInformation($"Activate user tracking. User resources  for compliance processing - " +
                     $"(mailboxes): {withPersonalInfo.Mailboxes.Count}; " +
                     $"sp sites: {withPersonalInfo.SPSites.Count}; ",
                     user?.UserPrincipalName);

                var theSameResources = IsActualComplianceConfig(withPersonalInfo, userTrackingData.ComplianceResources);
                var theSameRule = IsTheSameRule(userTrackingData, user, out string rule);
                var newRule = theSameRule ? null : rule;

                var theSameMembers = await IsTheSameMembers(userTrackingData);
                var newMembers = theSameMembers ? null : await GetCaseMembers();

                var complianceStatus = ComplianceProcessingResult.Done;
                if (theSameResources && theSameRule)
                {
                    await this.complianceCaseManagementService.ActivateComplianceCase(user, newMembers);
                }
                else
                {
                    complianceStatus = await this.complianceCaseManagementService.ActivateComplianceCaseWithNewResources(user, withPersonalInfo, newMembers, rule);
                }

                //If something happen due to processing, don't store new configuration
                if (complianceStatus == ComplianceProcessingResult.Done)
                {
                    var newResources = this.usersTrackingDataService.CreateComplianceResources(withPersonalInfo.SPSites, withPersonalInfo.Mailboxes);
                    this.usersTrackingDataService.SetUserTrackingUpdatedData(userTrackingData.Id, newResources, newRule, newMembers);
                    this.log.LogInformation($"User tracking activated. Storage record updated with Active Status", user.UserPrincipalName);
                    //remove litigation only after succesfull E5 ediscovery application
                    if (userTrackingData.Status == this.statuses.Litigation || userTrackingData.Status == this.statuses.LitigationWithConflicts)
                    {
                        await RemoveE3LitigationHold(userTrackingData);
                    }
                }
                else if (userTrackingData.Status == this.statuses.Litigation || userTrackingData.Status == this.statuses.LitigationWithConflicts)
                {
                    // do not remove litigation on errored ediscovery and do not forget about it been placed
                    this.usersTrackingDataService.SetUserTrackingLitigationToE5ActiveWithConflictStatus(userTrackingData.Id);
                    this.log.LogInformation($"User tracking activated with conflicts. Storage record updated with ActiveWithConflicts status", user.UserPrincipalName);
                }
                else
                {
                    this.usersTrackingDataService.SetUserTrackingActiveWithConflictStatus(userTrackingData.Id);
                    this.log.LogInformation($"User tracking activated with conflicts. Storage record updated with ActiveWithConflicts status", user.UserPrincipalName);
                }
                return ToTrackingStatus(complianceStatus);
            }
            catch (Exception ex)
            {
                this.log.LogWarning(ex, $"User tracking activation failed! EX: {ex.Message}", user?.UserPrincipalName);
                await ProcessFailedUserTracking(userTrackingData, "User tracking activation(restart) failed");
                return UserTrackingProcessingResult.Failed;
            }
        }

        private async Task<UserResourcesAccessMap> GetUserWithAccessMapAndPersonalInfo(IUserInfo user)
        {
            var userAccess = await userComplianceResourcesAccessService.GetUserResourcesAccessMap(user);
            if (userAccess == null)
            {
                throw new Exception($"Resourse Access map is NULL for user {user?.UserPrincipalName}");
            }
            var withPersonalInfo = IncludePersonalInfo(user, userAccess);
            return withPersonalInfo;
        }

        public async Task<UserTrackingProcessingResult> ActivateE3LitigationHold(IUserInfo user, IUserTrackingData userTrackingData)
        {
            try
            {
                this.log.LogInformation($"Activate user Litigation Hold for mailbox",
                     user?.UserPrincipalName);

                var complianceStatus = ComplianceProcessingResult.Litigation;
                complianceStatus = await this.complianceCaseManagementService.ActivateLitigationHold(user);


                //If something happen due to processing, don't store new configuration
                if (complianceStatus == ComplianceProcessingResult.Litigation)
                {
                    this.usersTrackingDataService.SetUserTrackingLitigationActiveStatus(userTrackingData.Id);
                    this.log.LogInformation($"User litigation hold activated. Storage record updated with Litigation Status", user.UserPrincipalName);
                }

                return ToTrackingStatus(complianceStatus);
            }
            catch (Exception ex)
            {
                this.log.LogWarning(ex, "User litigation hold activation failed!", user?.UserPrincipalName);
                await ProcessFailedUserTracking(userTrackingData, "User litigation hold failed");
                return UserTrackingProcessingResult.Failed;
            }
        }

        public async Task RemoveE3LitigationHold(IUserTrackingData userTrackingData, bool isFromUpdate = false)
        {
            try
            {
                this.log.LogInformation($"Activate user Litigation Hold for mailbox",
                     userTrackingData?.UserPrincipalName);

                var complianceStatus = ComplianceProcessingResult.Done;
                complianceStatus = await this.complianceCaseManagementService.RemoveLitigationHold(userTrackingData?.UserPrincipalName, isFromUpdate);


                //If something happen due to processing, don't store new configuration
                if (complianceStatus == ComplianceProcessingResult.Done)
                {
                    this.usersTrackingDataService.SetUserTrackingLitigationRemoved(userTrackingData.Id);
                    this.log.LogInformation($"User litigation hold removed.", userTrackingData?.UserPrincipalName);
                }
            }
            catch (Exception ex)
            {
                this.log.LogWarning(ex, "User litigation hold removal failed!", userTrackingData?.UserPrincipalName);
            }
        }

        public async Task<UserTrackingProcessingResult> ProcessActiveUserTracking(IUserInfo user, IUserTrackingData userTrackingData)
        {
            try
            {
                var dateTimeNow = DateTime.Now;
                UserResourcesAccessMap withPersonalInfo = await GetUserWithAccessMapAndPersonalInfo(user);

                this.log.LogInformation($"Update user tracking. User resources for compliance processing - " +
                     $"(mailboxes): {withPersonalInfo.Mailboxes.Count}; " +
                     $"sp sites: {withPersonalInfo.SPSites.Count}; ",
                     user?.UserPrincipalName);

                var theSameResources = IsActualComplianceConfig(withPersonalInfo, userTrackingData.ComplianceResources);

                var theSameRule = IsTheSameRule(userTrackingData, user, out var rule);
                var newRule = theSameRule ? null : rule;

                var theSameMembers = await IsTheSameMembers(userTrackingData);
                var newMembers = theSameMembers ? null : await GetCaseMembers();

                var complianceStatus = ComplianceProcessingResult.Done;
                if (theSameResources 
                    && theSameMembers
                    && theSameRule 
                    && userTrackingData.Status == statuses.Active)
                {
                    this.log.LogInformation("User tracking update skipped! Case has actual configuration", user?.UserPrincipalName);
                }
                else if (theSameRule
                    && userTrackingData.UserTrackingRangeEndDate != null
                    && userTrackingData.UserTrackingRangeEndDate < dateTimeNow)
                {
                    //case date range expired 
                    if (theSameMembers)
                    {
                        this.log.LogInformation("User tracking update skipped! Case date range has expired and no case member change needed", user?.UserPrincipalName);
                    }
                    else
                    {
                        this.log.LogInformation("Case date range has expired, updating only case members", user?.UserPrincipalName);
                        complianceStatus = await this.complianceCaseManagementService.UpdateUserComplianceCase(user, withPersonalInfo, newMembers, rule, true);
                    }
                }
                else
                {
                    complianceStatus = await this.complianceCaseManagementService.UpdateUserComplianceCase(user, withPersonalInfo, newMembers, rule);
                }


                //If something happen due to processing, don't store new configuration
                if (complianceStatus == ComplianceProcessingResult.Done)
                {
                    var newResources = this.usersTrackingDataService.CreateComplianceResources(withPersonalInfo.SPSites, withPersonalInfo.Mailboxes);
                    this.usersTrackingDataService.SetUserTrackingUpdatedData(userTrackingData.Id, newResources, newRule, newMembers);
                    this.log.LogInformation($"User tracking activated. Storage record updated with Active Status", user.UserPrincipalName);
                }
                else
                {
                    this.usersTrackingDataService.SetUserTrackingActiveWithConflictStatus(userTrackingData.Id);
                    this.log.LogInformation($"User tracking activated with conflicts. Storage record updated with ActiveWithConflicts status", user.UserPrincipalName);
                }

                this.log.LogInformation($"User tracking update done", user.UserPrincipalName);
                return ToTrackingStatus(complianceStatus);
            }
            catch (Exception ex)
            {
                this.log.LogWarning(ex, "User tracking update failed!", user?.UserPrincipalName);
                await ProcessFailedUserTracking(userTrackingData, $"Active user tracking update failed: {ex.Message}");
                return UserTrackingProcessingResult.Failed;
            }
        }

        public async Task<UserTrackingProcessingResult> CloseUserTracking(IUserTrackingData userTrackingData, bool isFromUpdate = false)
        {
            try
            {
                this.log.LogInformation($"Close user tracking", userTrackingData.UserPrincipalName);

                var res = await this.complianceCaseManagementService.CloseUserComplianceCase(userTrackingData.UserPrincipalName);

                var status = ToTrackingStatus(res);

                if (status == UserTrackingProcessingResult.Done)
                {
                    await RemoveE3LitigationHold(userTrackingData, isFromUpdate);
                }

                // rerun getting closed status second time after some time to refresh ediscovery UI (Microsoft bug)
                if (status == UserTrackingProcessingResult.Done && userTrackingData.Status == statuses.Closing)
                {
                    this.usersTrackingDataService.SetUserTrackingClosingRefreshStatus(userTrackingData.Id);
                    this.log.LogInformation($"User tracking closed", userTrackingData.UserPrincipalName);
                }

                // rerun getting closed status second time after some time to refresh ediscovery UI (Microsoft bug)
                if (status == UserTrackingProcessingResult.Done && userTrackingData.Status == statuses.ClosingRefresh)
                {
                    this.usersTrackingDataService.SetUserTrackingClosedStatus(userTrackingData.Id);
                    this.log.LogInformation($"User tracking closed", userTrackingData.UserPrincipalName);
                }

                if (status == UserTrackingProcessingResult.Skipped)
                {
                    this.usersTrackingDataService.SetUserTrackingClosingStatus(userTrackingData.Id);
                    this.log.LogInformation($"User tracking closing skipped", userTrackingData.UserPrincipalName);
                }

                return status;
            }
            catch (Exception ex)
            {
                this.log.LogWarning(ex, "User tracking closing failed!", userTrackingData?.UserPrincipalName);
                await ProcessFailedUserTracking(userTrackingData, "Active user tracking closing failed");
                return UserTrackingProcessingResult.Failed;
            }
        }

        private async Task ProcessFailedUserTracking(IUserTrackingBasicData userTrackingBasicData, string reason)
        {
            try
            {
                this.usersTrackingDataService.SetUserTrackingFailedStatus(userTrackingBasicData.Id);
                await this.userNotificationService.SendFailedUserTrackingOperationNotification(userTrackingBasicData.UserPrincipalName, reason);
                this.log.LogInformation($"Failed user tracking orperation notification sent. Reason: {reason}", userTrackingBasicData?.UserPrincipalName);
            }
            catch (Exception ex)
            {
                this.log.LogWarning(ex, "Cant' process failed user tracking!", userTrackingBasicData?.UserPrincipalName);
            }
        }

        private bool IsActualComplianceConfig(UserResourcesAccessMap map, IUserComplianceResources resources)
        {
            if (resources == null)
            {
                return false;
            }

            var spHasDifferences = map.SPSites.Except(resources.SitesUrls).Concat(resources.SitesUrls.Except(map.SPSites)).Any();
            var teamHasDifferences = map.Mailboxes.Except(resources.Mailboxes).Concat(resources.Mailboxes.Except(map.Mailboxes)).Any();

            return !spHasDifferences && !teamHasDifferences;
        }

        private UserResourcesAccessMap IncludePersonalInfo(IUserInfo user, UserResourcesAccessMap userAccess)
        {
            //Include personal site url
            var personalSiteUrl = this.sPTenantService.GetUserPersonalSite(user.UserPrincipalName);
            if (!string.IsNullOrEmpty(personalSiteUrl))
            {
                userAccess.SPSites.Add(personalSiteUrl.TrimEnd('/'));
            }


            //Add user mailbox if it exists to exchange locations
            if (!string.IsNullOrEmpty(user.Mail))
            {
                userAccess.Mailboxes.Add(user.Mail);
            }

            return new UserResourcesAccessMap
            {
                Mailboxes = userAccess.Mailboxes.Distinct().ToList(),
                SPSites = userAccess.SPSites.Distinct().ToList()
            };
        }

        private async Task<bool> IsTheSameMembers(IUserTrackingData userTrackingData)
        {
            if (userTrackingData.CaseMembers == null)
            {
                return false;
            }

            var members = await GetCaseMembers();
            return userTrackingData.CaseMembers.Count == members.Count &&
                userTrackingData.CaseMembers.TrueForAll(c => members.Contains(c));
        }

        private async Task<List<string>> GetCaseMembers()
        {
            if (complianceCaseMembers == null)
            {
                var users = await this.graphAppOnlyGroupsService.GetGroupTransitiveMembers(this.complianceCaseMembersGroupId);
                complianceCaseMembers = users.Select(c => c.UserPrincipalName).ToList();
            }

            return complianceCaseMembers;
        }

        private bool IsTheSameRule(IUserTrackingData userTrackingData, IUserInfo user, out string rule)
        {
            rule = GenerateRule(user, userTrackingData);
            if (userTrackingData.CaseRule != null)
            {
                return userTrackingData.CaseRule.Equals(rule, System.StringComparison.InvariantCultureIgnoreCase);
            }

            return false;
        }

        private static string GenerateRule(IUserInfo user, IUserTrackingData userTrackingData)
        {
            string rule = ComplianceConstants.ComplianceRuleNoDate.Replace("{{UserName}}", user.DisplayName);
            if (userTrackingData.UserTrackingRangeStartDate != null && userTrackingData.UserTrackingRangeEndDate != null)
            {
                rule = ComplianceConstants.ComplianceRuleBothDates
                    .Replace("{{StartDate}}", userTrackingData.UserTrackingRangeStartDate.Value.AddDays(-1).ToString("yyyy-MM-dd"))
                    .Replace("{{EndDate}}", userTrackingData.UserTrackingRangeEndDate.Value.AddDays(1).ToString("yyyy-MM-dd"))
                    .Replace("{{UserName}}", user.DisplayName);
            }
            else if (userTrackingData.UserTrackingRangeStartDate != null)
            {
                rule = ComplianceConstants.ComplianceRuleStartDate
                    .Replace("{{StartDate}}", userTrackingData.UserTrackingRangeStartDate.Value.AddDays(-1).ToString("yyyy-MM-dd"))
                    .Replace("{{UserName}}", user.DisplayName);
            }
            else if (userTrackingData.UserTrackingRangeEndDate != null)
            {
                rule = ComplianceConstants.ComplianceRuleEndDate
                    .Replace("{{EndDate}}", userTrackingData.UserTrackingRangeEndDate.Value.AddDays(1).ToString("yyyy-MM-dd"))
                    .Replace("{{UserName}}", user.DisplayName);
            }

            return rule;
        }

        private UserTrackingProcessingResult ToTrackingStatus(ComplianceProcessingResult result)
        {
            switch (result)
            {
                case ComplianceProcessingResult.Done:
                case ComplianceProcessingResult.DoneWithConflicts:
                    {
                        return UserTrackingProcessingResult.Done;
                    }
                case ComplianceProcessingResult.Skipped:
                case ComplianceProcessingResult.SkippedWithConflicts:
                    {
                        return UserTrackingProcessingResult.Skipped;
                    }
                case ComplianceProcessingResult.Litigation:
                    {
                        return UserTrackingProcessingResult.Litigation;
                    }
                default:
                    {
                        return UserTrackingProcessingResult.Done;
                    }
            }
        }

    }
}

