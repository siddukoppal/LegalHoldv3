using System;
using System.Threading.Tasks;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.DurableTask;
using GraphAPI;
using LH.Data;
using LH.Functions.Models;
using System.Collections.Generic;
using Microsoft.Extensions.Options;
using LH.Shared;

namespace LH.Functions
{
    internal class UserTrackingsActivationActivityFunction
    {
        private readonly ComplianceManagementSettings options;
        private readonly ILoggerService<UserTrackingsActivationActivityFunction> log;
        private readonly IGraphAppOnlyUserService graphUserService;
        private readonly IUserTrackingsDataService userTrackingsDataService;
        private readonly ITrackingStatuses trackingStatuses;
        private readonly IUserTrackingsProcessingService userTrackingsProccessingService;
        private readonly IUserNotificationService userNotificationService;
        private readonly ILicenseTypes licenseTypes;
        private readonly ITrackingStatuses statuses;


        public UserTrackingsActivationActivityFunction(
            IOptions<ComplianceManagementSettings> options,
            IGraphAppOnlyUserService graphUserService,
            IUserTrackingsDataService userTrackingsDataService,
            IUserTrackingsProcessingService userTrackingsProccessingService,
            ITrackingStatuses trackingStatuses,
            IUserNotificationService userNotificationService,
            ILoggerService<UserTrackingsActivationActivityFunction> log,
            ILicenseTypes licenseTypes)
        {
            this.options = options.Value;
            this.log = log;
            this.log.Prefix = "USER_TRACKINGS_ACTIVATION_FUNCTION";
            this.graphUserService = graphUserService;
            this.trackingStatuses = trackingStatuses;
            this.userTrackingsProccessingService = userTrackingsProccessingService;
            this.userTrackingsDataService = userTrackingsDataService;
            this.userNotificationService = userNotificationService;
            this.licenseTypes = licenseTypes;
            this.statuses = trackingStatuses;
        }


        [FunctionName(FunctionsConstants.FuncNames.UserTrackingsActivationActivity)]
        public async Task Run([ActivityTrigger] IDurableActivityContext context)
        {
            try
            {
                if (context.GetInput<string>() != FunctionsConstants.Instances.GlobalInstance)
                {
                    this.log.LogWarning("Legacy instance! Activity cancelled!");
                    return;
                }

                this.log.LogInformation("Start activation of user trackings!");
                var userTrackings = userTrackingsDataService.GetAllUserTrackingsBaseDataForActivation();

                var operationStatuses = new List<UserTrackingProcessingResult>();

                int counter = 0;
                foreach (var userTracking in userTrackings)
                {
                    counter++;
                    try
                    {
                        var actualData = this.userTrackingsDataService.GetUserTracking(userTracking.Id);
                        var userInfo = await this.graphUserService.GetUserOnly(actualData.UserPrincipalName);
                        if (userInfo != null || actualData.LicenseType == null)
                        {
                            if (actualData.Status == trackingStatuses.New || actualData.Status == trackingStatuses.Restart 
                                || actualData.Status != this.statuses.Litigation || actualData.Status != this.statuses.LitigationWithConflicts)
                            {
                                // priority rechecking e3 with litigation on if e5 assigned
                                if (actualData.LicenseType == licenseTypes.E5)
                                {
                                    var res = await this.userTrackingsProccessingService.ActivateUserTracking(userInfo, actualData);
                                    operationStatuses.Add(res);
                                   
                                   
                                }
                                // doing nothing on e3 litigation hold already applied 
                                else if (actualData.LicenseType == licenseTypes.E3
                                    && actualData.Status != this.statuses.Litigation && actualData.Status != this.statuses.LitigationWithConflicts)
                                {
                                    var res = await this.userTrackingsProccessingService.ActivateE3LitigationHold(userInfo, actualData);
                                    operationStatuses.Add(res);
                                }
                            }
                            else
                            {
                                this.log.LogWarning($"User tracking has actual status - {actualData.Status}. Processing skipped!.", actualData?.UserPrincipalName, actualData?.Id);
                                operationStatuses.Add(UserTrackingProcessingResult.Skipped);
                            }
                        }
                        else
                        {
                            this.log.LogWarning($"User tracking has new/restart status but user {actualData?.UserPrincipalName} not found. User tracking processing skipped",
                                actualData?.UserPrincipalName, actualData?.Id);
                            operationStatuses.Add(UserTrackingProcessingResult.Skipped);
                        }

                    }
                    catch (Exception ex)
                    {
                        this.log.LogWarning(ex, "User tracking activation has been failed.", userTracking?.UserPrincipalName, userTracking?.Id);
                        operationStatuses.Add(UserTrackingProcessingResult.Failed);
                    }
                    if (counter % (options.ResetAppAfter / 10) == 0)
                    {
                        this.log.LogWarning($"Processed {counter} users.");
                    }
                    if (options.ResetAppAfter > 0 && counter % options.ResetAppAfter == 0)
                    {
                        await this.userTrackingsProccessingService.FreeUpMemoryByReset();
                    }
                }

                await this.userNotificationService.SendActivationReport(userTrackings.Count, operationStatuses);

                this.log.LogInformation("Activation of user trackings done!");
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
