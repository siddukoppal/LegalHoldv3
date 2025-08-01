using System;
using System.Threading.Tasks;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.DurableTask;
using LH.Data;
using GraphAPI;
using LH.Functions.Models;
using System.Collections.Generic;
using Microsoft.Extensions.Options;
using LH.Shared;

namespace LH.Functions
{
    internal class UserTrackingsUpdateActivityFunction
    {
        private readonly ComplianceManagementSettings options;
        private readonly ILoggerService<UserTrackingsUpdateActivityFunction> log;
        private readonly IGraphAppOnlyUserService graphUserService;
        private readonly IUserTrackingsDataService userTrackingsDataService;
        private readonly ITrackingStatuses trackingStatuses;
        private readonly IUserTrackingsProcessingService userTrackingsProccessingService;
        private readonly IUserNotificationService userNotificationService;

        public UserTrackingsUpdateActivityFunction(
            IOptions<ComplianceManagementSettings> options,
            IGraphAppOnlyUserService graphUserService,
            IUserTrackingsDataService userTrackingsDataService,
            IUserTrackingsProcessingService userTrackingsProccessingService,
            ITrackingStatuses trackingStatuses,
            IUserNotificationService userNotificationService,
            ILoggerService<UserTrackingsUpdateActivityFunction> log
            )
        {
            this.options = options.Value;
            this.log = log;
            this.log.Prefix = "USER_TRACKINGS_UPDATE_FUNCTION";
            this.graphUserService = graphUserService;
            this.trackingStatuses = trackingStatuses;
            this.userTrackingsProccessingService = userTrackingsProccessingService;
            this.userTrackingsDataService = userTrackingsDataService;
            this.userNotificationService = userNotificationService;
        }

        [FunctionName(FunctionsConstants.FuncNames.UserTrackingsUpdateActivity)]
        public async Task Run([ActivityTrigger] IDurableActivityContext context)
        {

            try
            {
                if (context.GetInput<string>() != FunctionsConstants.Instances.GlobalInstance)
                {
                    this.log.LogWarning("Legacy instance! Activity cancelled!");
                    return;
                }

                this.log.LogInformation("Start processing of active user trackings!");
                var userTrackings = userTrackingsDataService.GetAllActiveUserTrackingsBaseData();

                var operations = new List<UserTrackingProcessingResult>();
                int counter = 0;
                foreach (var userTracking in userTrackings)
                {
                    counter++;
                    try
                    {
                        var actualData = this.userTrackingsDataService.GetUserTracking(userTracking.Id);

                        if (actualData.Status == trackingStatuses.Active || actualData.Status == trackingStatuses.ActiveWithConflicts)
                        {
                            if (actualData.UserTrackingRangeEndDate == null)
                            {
                                var userInfo = await this.graphUserService.GetUserOnly(actualData.UserPrincipalName);
                                if (userInfo != null)
                                {
                                    var res = await this.userTrackingsProccessingService.ProcessActiveUserTracking(userInfo, actualData);
                                    operations.Add(res);
                                }
                                else
                                {
                                    this.log.LogWarning($"User tracking has active status but user {actualData?.UserPrincipalName} not found. Active user tracking processing skipped", actualData?.UserPrincipalName, actualData?.Id);
                                    operations.Add(UserTrackingProcessingResult.Skipped);
                                }
                            }
                            else
                            {
                                this.log.LogWarning($"Active user tracking {actualData.UserPrincipalName} has end date passed {actualData.UserTrackingRangeEndDate}. Processing skipped!.");
                                operations.Add(UserTrackingProcessingResult.Skipped);
                            }
                        }
                        else if (actualData.Status == trackingStatuses.Closing || actualData.Status == trackingStatuses.ClosingRefresh)
                        {
                            var res = await this.userTrackingsProccessingService.CloseUserTracking(actualData, true);
                            operations.Add(res);
                        }
                        else
                        {
                            this.log.LogWarning($"Active user tracking has actual status - {actualData.Status}. Processing skipped!.");
                            operations.Add(UserTrackingProcessingResult.Skipped);
                        }

                    }
                    catch (Exception ex)
                    {
                        this.log.LogWarning(ex, "Active user tracking processing has been failed.", userTracking?.UserPrincipalName, userTracking?.Id);
                        operations.Add(UserTrackingProcessingResult.Failed);
                    }

                    if (counter % (options.ResetAppAfter / 10) == 0)
                    {
                        this.log.LogWarning($"Processed {counter} changed user.");
                    }
                    if (options.ResetAppAfter > 0 && counter % options.ResetAppAfter == 0)
                    {
                        await this.userTrackingsProccessingService.FreeUpMemoryByReset();
                    }
                }

                await this.userNotificationService.SendUpdateReport(userTrackings.Count, operations);
                this.log.LogInformation("Processing of active user trackings done!");
            }
            catch (Exception ex)
            {
                this.log.LogError(ex, "");
                //TODO: Mail notification potentially
                throw ex;
            }

        }
    }
}
