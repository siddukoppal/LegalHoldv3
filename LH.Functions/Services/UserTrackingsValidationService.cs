using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using LH.Data;
using LH.Functions.Models;

using GraphAPI;
using Microsoft.Extensions.Options;
using LH.Shared;

namespace LH.Functions.Services
{
    internal class UserTrackingsValidationService : IUserTrackingsValidationService
    {
        private const string logPrefix = "USERS_TRACKINGS_VALIDATION";

        private readonly IUserTrackingsDataService userTrackingsDataService;
        private readonly IGraphAppOnlyUserService graphUserService;
        private readonly ILoggerService<UserTrackingsValidationService> log;
        private readonly ILicenseTypes licenseTypes;
        private readonly IProductLicenseService productLicenseService;

        public UserTrackingsValidationService(
            IUserTrackingsDataService userTrackingsDataService,
            IGraphAppOnlyUserService graphUserService,
            ILoggerService<UserTrackingsValidationService> log,
            IOptions<UserValidationSettings> options,
            IProductLicenseService productLicenseService,
            ILicenseTypes licenseTypes)
        {
            this.userTrackingsDataService = userTrackingsDataService;
            this.graphUserService = graphUserService;
            this.log = log;
            this.log.Prefix = logPrefix;
            this.licenseTypes = licenseTypes;
            this.productLicenseService = productLicenseService;
        }

        public async Task<ValidationResults> ValidateAllActiveTrackings()
        {
            var activeTrackingsData = this.userTrackingsDataService.GetAllActiveUserTrackingsBaseData();
            return await ValidateUserTrackings(activeTrackingsData);
        }

        public async Task<ValidationResults> ValidateAllTrackingsForActivation()
        {
            var activeTrackingsData = this.userTrackingsDataService.GetAllUserTrackingsBaseDataForActivation();
            return await ValidateUserTrackings(activeTrackingsData);
        }

        private async Task<ValidationResults> ValidateUserTrackings(List<IUserTrackingBasicData> userTrackings)
        {
            var SKUsWithAdvancedEdiscovery = await this.productLicenseService.GetTenantSKUsWithAdvancedEdiscovery();
            var SKUsWithLitigationHold = await this.productLicenseService.GetTenantSKUsWithLitigationHold();

            var results = ValidationResults.New();
            foreach (var tracking in userTrackings)
            {
                try
                {
                    var aadUser = await this.graphUserService.GetUserWithLicenses(tracking.UserPrincipalName);

                    //Check if person exists in AAD
                    if (aadUser != null)
                    {
                        // contains any license with advanced ediscovery?
                        if (aadUser.Licenses.Intersect(SKUsWithAdvancedEdiscovery).Any())
                        {
                            log.LogInformation($"User {tracking?.UserPrincipalName} has E5 or equivalent license");

                            results.ValidUserTrackings.Add(new ValidUserTracking { Data = tracking, User = aadUser, LicenseType = licenseTypes.E5 });
                        }
                        // contains any license allowing to put mailbox on litigation hold
                        else if (aadUser.Licenses.Intersect(SKUsWithLitigationHold).Any())
                        {
                            log.LogInformation($"User {tracking?.UserPrincipalName} has E3 or equivalent license");

                            results.ValidUserTrackings.Add(new ValidUserTracking
                            {
                                Data = tracking,
                                User = aadUser,
                                LicenseType = licenseTypes.E3,
                                CurrentLicense = string.Join(", ", aadUser.Licenses.Select(id => this.productLicenseService.GetSKU(id)?.Result.SkuPartNumber).Where(name => !string.IsNullOrWhiteSpace(name)))
                            });
                        }
                        else
                        {
                            log.LogWarning($"Can't validate user in AAD. License not assigned.", tracking?.UserPrincipalName, tracking?.Id);

                            results.InvalidUserTrackings.Add(new InvalidUserTracking { Data = tracking, LicenseNotApplied = true, UserNotFound = false });
                        }
                    }
                    else
                    {
                        log.LogWarning($"Can't validate user in AAD. User not found.", tracking?.UserPrincipalName, tracking?.Id);
                        // TODO: make sure we are handling removed (leavers) users properly. should we validate their license at all?

                        results.InvalidUserTrackings.Add(new InvalidUserTracking { Data = tracking, LicenseNotApplied = true, UserNotFound = true });
                    }
                }
                catch (Exception ex)
                {
                    log.LogError(ex, $"Can't validate user from user tracking. Request will be skipped till next execution.", tracking?.UserPrincipalName, tracking?.Id);
                }
            }

            return results;
        }
    }
}
