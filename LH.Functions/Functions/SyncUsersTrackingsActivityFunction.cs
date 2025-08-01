using System;
using System.Threading.Tasks;
using Microsoft.Azure.WebJobs;
using LH.Functions.Services;
using Microsoft.Azure.WebJobs.Extensions.DurableTask;
using LH.Shared;

namespace LH.Functions
{
    internal class SyncUserTrackingsActivityFunction
    {
        private readonly ILoggerService<SyncUserTrackingsActivityFunction> log;
        private readonly IUsersSynchronizationService usersSynchronizationService;

        public SyncUserTrackingsActivityFunction(
            ILoggerService<SyncUserTrackingsActivityFunction> log,
            IUsersSynchronizationService usersSynchronizationService)
        {
            this.log = log;
            this.log.Prefix = "USERS_TRACKINGS_SYNCHRONIZATION_FUNCTION";
            this.usersSynchronizationService = usersSynchronizationService;
        }

        [FunctionName(FunctionsConstants.FuncNames.UsersSynchronizationActivity)]
        public async Task Run([ActivityTrigger] IDurableActivityContext context)
        {
            try
            {
                if (context.GetInput<string>() != FunctionsConstants.Instances.GlobalInstance)
                {
                    this.log.LogWarning("User Synch Context :" + context.GetInput<string>());
                    this.log.LogInformation("User Synch Global instance :" + FunctionsConstants.Instances.GlobalInstance);
                    this.log.LogWarning("Legacy instance! Activity cancelled!");
                    return;
                }
               // this.log.LogInformation("User Synch Context :" + context.GetInput<string>());
               // this.log.LogInformation("User Synch Global instance :" + FunctionsConstants.Instances.GlobalInstance);
                this.log.LogInformation("Start user trackings synchronization between Service now and system!");
                await this.usersSynchronizationService.SyncUsersForTracking();
                this.log.LogInformation("user trackings synchronization between Service now and system done!");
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
