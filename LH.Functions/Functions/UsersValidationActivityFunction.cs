using System;
using System.Threading.Tasks;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.DurableTask;
using System.Linq;
using LH.Data;
using LH.Shared;

namespace LH.Functions
{
    internal class UsersValidationActivityFunction
    {
        private readonly ILoggerService<UsersValidationActivityFunction> log;
        private readonly IUserTrackingsValidationService userTrackingsValidationService;
        private readonly IUserTrackingsDataService usersTrackingDataService;
        private readonly IUserNotificationService userNotificationService;
        private readonly IProductLicenseService productLicenseService;
        private readonly ILicenseTypes licenseTypes;

        public UsersValidationActivityFunction(
            ILoggerService<UsersValidationActivityFunction> log,
            IUserNotificationService userNotificationService,
            IUserTrackingsValidationService userTrackingsValidationService,
            IUserTrackingsDataService usersTrackingDataService,
            ILicenseTypes licenseTypes,
            IProductLicenseService productLicenseService)
        {
            this.log = log;
            this.licenseTypes = licenseTypes;
            this.log.Prefix = "USERS_VALIDATION_FUNCTION";
            this.userTrackingsValidationService = userTrackingsValidationService;
            this.usersTrackingDataService = usersTrackingDataService;
            this.userNotificationService = userNotificationService;
            this.productLicenseService = productLicenseService;
        }

        [FunctionName(FunctionsConstants.FuncNames.UsersValidationActivity)]
        public async Task Run([ActivityTrigger] IDurableActivityContext context)
        {
            try
            {
                if (context.GetInput<string>() != FunctionsConstants.Instances.GlobalInstance)
                {
                    this.log.LogWarning("Legacy instance! Activity cancelled!");
                    return;
                }

                this.log.LogInformation("Start user trackings validation!");

                // pre-fetch SKUs, but could be removed from here tbh
                this.log.LogInformation("START: Getting Tenant SKUs with Advanced eDiscovery");
                var highSKUs = await this.productLicenseService.GetTenantSKUsWithAdvancedEdiscovery();
                this.log.LogInformation($"FINISH: Getting Tenant SKUs with Advanced eDiscovery: {String.Join(", ", highSKUs)}");

                var activeTrackingsResults = await this.userTrackingsValidationService.ValidateAllActiveTrackings();
                var trackingsForActivationResults = await this.userTrackingsValidationService.ValidateAllTrackingsForActivation();

                this.log.LogInformation($"Valid active user trackings:{activeTrackingsResults.ValidUserTrackings.Count}");
                this.log.LogInformation($"Valid trackings for activation:{trackingsForActivationResults.ValidUserTrackings.Count}");
                this.log.LogInformation($"Invalid active user trackings: {activeTrackingsResults.InvalidUserTrackings.Count}");
                this.log.LogInformation($"Invalid user trackings for activation: {trackingsForActivationResults.InvalidUserTrackings.Count}");

                int countValid = 0;
                foreach (var valid in activeTrackingsResults.ValidUserTrackings.Concat(trackingsForActivationResults.ValidUserTrackings))
                {
                    countValid++;
                    try
                    {
                        usersTrackingDataService.SetValidationResults(valid.Data.Id, true, valid.LicenseType, true);
                    }
                    catch (Exception ex)
                    {
                        this.log.LogWarning(ex, "Can't update validation state", valid?.Data?.UserPrincipalName, valid?.Data?.Id);
                    }
                    if (countValid % 100 == 0)
                    {
                        this.log.LogInformation($"Updated {countValid} valid records");
                    }
                }

                int countInvalid = 0;
                var allInvalidTrackings = activeTrackingsResults.InvalidUserTrackings.Concat(trackingsForActivationResults.InvalidUserTrackings);
                foreach (var invalid in allInvalidTrackings)
                {
                    countInvalid++;
                    try
                    {
                        usersTrackingDataService.SetValidationResults(invalid.Data.Id, !invalid.LicenseNotApplied, null, !invalid.UserNotFound);
                        this.log.LogInformation("Invalid user tracking validation stored", invalid?.Data?.UserPrincipalName, invalid?.Data?.Id);
                    }
                    catch (Exception ex)
                    {
                        this.log.LogWarning(ex, "Can't update validation state for invalid tracking", invalid?.Data?.UserPrincipalName, invalid?.Data?.Id);
                    }
                    if (countInvalid % 100 == 0)
                    {
                        this.log.LogInformation($"Updated {countInvalid} invalid records");
                    }
                }

                // send notification for licensed user with missing E5 Audit license
                var e3LicensedUsers = trackingsForActivationResults.ValidUserTrackings.Where(tracking => tracking.LicenseType == this.licenseTypes.E3).Concat(activeTrackingsResults.ValidUserTrackings.Where(tracking => tracking.LicenseType == this.licenseTypes.E3));
                await userNotificationService.SendUnderlicensedUsersNotification(e3LicensedUsers.ToList());

                // sending notifications for missing license and missing users
                await userNotificationService.SendInvalidUsersNotification(allInvalidTrackings.ToList());

                this.log.LogInformation("Users trackings validation done!");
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
