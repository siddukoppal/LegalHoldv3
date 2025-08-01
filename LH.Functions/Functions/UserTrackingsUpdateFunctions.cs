using System;
using System.Threading.Tasks;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.DurableTask;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.AspNetCore.Http;
using LH.Shared;

namespace LH.Functions
{
    internal class UserTrackingsUpdateFunctions
    {
        private static readonly string updateUserTrackingsFlowInstance = FunctionsConstants.Instances.UserTrackingsUpdateOrchestrationInstancePrefix + Guid.NewGuid().ToString();
        private readonly ILoggerService<UserTrackingsUpdateFunctions> log;

        public UserTrackingsUpdateFunctions(ILoggerService<UserTrackingsUpdateFunctions> log)
        {
            this.log = log;
            this.log.Prefix = "ORHECSTRATION";
        }

        //For some maintenance purposes
        [FunctionName(FunctionsConstants.FuncNames.UserTrackingsUpdateFlowHttpRun)]
        public async Task LegalHoldProcessingHttpRun(
             [HttpTrigger(AuthorizationLevel.Function, "get", Route = null)] HttpRequest req,
             [DurableClient] IDurableOrchestrationClient starter)
        {
            await StartOrhestratorFunction(starter, updateUserTrackingsFlowInstance);
        }

        [FunctionName(FunctionsConstants.FuncNames.UserTrackingsUpdateFlowRun)]
        public async Task UserTrackingsUpdateFlowOrhestrator(
             [OrchestrationTrigger] IDurableOrchestrationContext context,
             [DurableClient] IDurableOrchestrationClient starter)
        {
            await StartOrhestratorFunction(starter, updateUserTrackingsFlowInstance);
        }

        [FunctionName(FunctionsConstants.FuncNames.UserTrackingsUpdateFlowRunOrhestrator)]
        public async Task UserTrackingsUpdateFlowRunOrhestrator([OrchestrationTrigger] IDurableOrchestrationContext context)
        {
            if (context.InstanceId != updateUserTrackingsFlowInstance)
            {
                this.log.LogWarning($"Function '{FunctionsConstants.FuncNames.UserTrackingsUpdateFlowRunOrhestrator}' instance is legacy! Execution skipped!");
                return;
            }

            await context.CallActivityAsync(FunctionsConstants.FuncNames.UserTrackingsUpdateActivity , FunctionsConstants.Instances.GlobalInstance);
        }

        private async Task StartOrhestratorFunction(IDurableOrchestrationClient starter, string instanceId)
        {
            //Check previous execution

            var activeInstance = await starter.GetStatusAsync(instanceId);
            if (activeInstance == null
            || activeInstance.RuntimeStatus == OrchestrationRuntimeStatus.Completed
            || activeInstance.RuntimeStatus == OrchestrationRuntimeStatus.Failed
            || activeInstance.RuntimeStatus == OrchestrationRuntimeStatus.Terminated)
            {
                await starter.StartNewAsync(FunctionsConstants.FuncNames.UserTrackingsUpdateFlowRunOrhestrator, instanceId);
            }
            else
            {
                this.log.LogInformation($"Function '{FunctionsConstants.FuncNames.UserTrackingsUpdateFlowRunOrhestrator}' still in progress. New instance of execution will not be started");
            }
        }
    }
}
