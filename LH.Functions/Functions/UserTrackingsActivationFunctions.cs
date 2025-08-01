using System;
using System.Threading.Tasks;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.DurableTask;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.AspNetCore.Http;
using LH.Shared;

namespace LH.Functions
{
    internal class UserTrackingsActivationFunctions
    {
        private static readonly string userTrackingsActivationFlowInstance = FunctionsConstants.Instances.UserTrackingsActivationOrchestrationInstancePrefix + Guid.NewGuid().ToString();
        private readonly ILoggerService<UserTrackingsActivationFunctions> log;

        public UserTrackingsActivationFunctions(ILoggerService<UserTrackingsActivationFunctions> log)
        {
            this.log = log;
            this.log.Prefix = "ORHECSTRATION";
        }

        //For some maintenance purposes
        [FunctionName(FunctionsConstants.FuncNames.UserTrackingsActivationFlowHttpRun)]
        public async Task LegalHoldProcessingHttpRun(
             [HttpTrigger(AuthorizationLevel.Function, "get", Route = null)] HttpRequest req,
             [DurableClient] IDurableOrchestrationClient starter)
        {
            await StartOrhestratorFunction(starter, userTrackingsActivationFlowInstance);
        }

        [FunctionName(FunctionsConstants.FuncNames.UserTrackingsActivationFlowRun)]
        public async Task UserTrackingsUpdateFlowOrhestrator(
             [OrchestrationTrigger] IDurableOrchestrationContext context,
             [DurableClient] IDurableOrchestrationClient starter)
        {
            await StartOrhestratorFunction(starter, userTrackingsActivationFlowInstance);
        }

        [FunctionName(FunctionsConstants.FuncNames.UserTrackingsActivationFlowRunOrhestrator)]
        public async Task UserTrackingsActivationFlowRunOrhestrator([OrchestrationTrigger] IDurableOrchestrationContext context)
        {
            if (context.InstanceId != userTrackingsActivationFlowInstance)
            {
                this.log.LogWarning($"Function '{FunctionsConstants.FuncNames.UserTrackingsActivationFlowRunOrhestrator}' instance is legacy! Execution skipped!");
                return;
            }

            await context.CallActivityAsync(FunctionsConstants.FuncNames.UserTrackingsActivationActivity, FunctionsConstants.Instances.GlobalInstance);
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
                await starter.StartNewAsync(FunctionsConstants.FuncNames.UserTrackingsActivationFlowRunOrhestrator, instanceId);
            }
            else
            {
                this.log.LogInformation($"Function '{FunctionsConstants.FuncNames.UserTrackingsActivationFlowRunOrhestrator}' still in progress. New instance of execution will not be started");
            }
        }


    }
}
