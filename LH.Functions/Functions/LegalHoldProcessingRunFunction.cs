using System;
using System.Threading.Tasks;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.DurableTask;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.AspNetCore.Http;
using LH.Shared;

namespace LH.Functions
{
    internal class LegalHoldProcessingRunFunction
    {
        private static readonly string mainOrchestrationInstance = FunctionsConstants.Instances.MainOrchestrationInstancePrefix + Guid.NewGuid().ToString();
        private readonly ILoggerService<LegalHoldProcessingRunFunction> log;

        public LegalHoldProcessingRunFunction(ILoggerService<LegalHoldProcessingRunFunction> log)
        {
            this.log = log;
            this.log.Prefix = "ORHECSTRATION";
        }

        [FunctionName(FunctionsConstants.FuncNames.LegalHoldProcessingRun)]
        public async Task LegalHoldOrchestrationStartFunction(
           [TimerTrigger("%FuncSettings:LegalHoldProcessingRun%"
             ,
        #if DEBUG
        RunOnStartup = true
        #endif
            )] TimerInfo myTimer,
             [DurableClient] IDurableOrchestrationClient starter)
        {
            var config = new MainOrhestrationConfig
            {
                RunUserTrackingsUpdate = true,
                RunUserTrackingsActivation = true
            };

            await StartOrhestratorFunction(starter, config, mainOrchestrationInstance);
        }

        //For some maintenance purposes
        [FunctionName(FunctionsConstants.FuncNames.LegalHoldProcessingHttpRun)]
        public async Task LegalHoldProcessingHttpRun(
             [HttpTrigger(AuthorizationLevel.Function, "get", Route = null)] HttpRequest req,
             [DurableClient] IDurableOrchestrationClient starter)
        {
            string disableNewUserTrackingsStr = req.Query["disableNewUserTrackings"];
            bool.TryParse(disableNewUserTrackingsStr, out bool disableNewUserTrackings);
            string disableActiveUserTrackingsStr = req.Query["disableActiveUserTrackings"];
            bool.TryParse(disableActiveUserTrackingsStr, out bool disableActiveUserTrackings);

            var config = new MainOrhestrationConfig
            {
                RunUserTrackingsUpdate = !disableActiveUserTrackings,
                RunUserTrackingsActivation = !disableNewUserTrackings
            };

            await StartOrhestratorFunction(starter, config, mainOrchestrationInstance);
        }

        [FunctionName(FunctionsConstants.FuncNames.LegalHoldProcessingRunOrchestrator)]
        public async Task RunMainProcessingOrchestrator(
         [OrchestrationTrigger] IDurableOrchestrationContext context)
        {

            var input = context.GetInput<MainOrhestrationConfig>();
            //if (context.InstanceId != mainOrchestrationInstance)
            //{
            //    this.log.LogWarning($"Function '{FunctionsConstants.FuncNames.LegalHoldProcessingRunOrchestrator}' instance is legacy! Execution skipped!");
            //    return;
            //}

            await context.CallActivityAsync(FunctionsConstants.FuncNames.UsersSynchronizationActivity, FunctionsConstants.Instances.GlobalInstance);
            await context.CallActivityAsync(FunctionsConstants.FuncNames.UsersValidationActivity, FunctionsConstants.Instances.GlobalInstance);
            await context.CallActivityAsync(FunctionsConstants.FuncNames.SharePointAccessExtractionActivity, FunctionsConstants.Instances.GlobalInstance);

            //Trigger new cases processing workflow
            if (input.RunUserTrackingsActivation)
            {
                context.StartNewOrchestration(FunctionsConstants.FuncNames.UserTrackingsActivationFlowRun, null);
            }
            else
            {
                log.LogWarning($"'{FunctionsConstants.FuncNames.UserTrackingsActivationFlowRun}' orchestration starting disabled in main orhestration config!");
            }

            //Trigger existed cases processing workflow
            if (input.RunUserTrackingsUpdate)
            {
                context.StartNewOrchestration(FunctionsConstants.FuncNames.UserTrackingsUpdateFlowRun, FunctionsConstants.Instances.GlobalInstance);
            }
            else
            {
                log.LogWarning($"'{FunctionsConstants.FuncNames.UserTrackingsUpdateFlowRun}' orchestration starting disabled in main orhestration config!");
            }
        }


        private async Task StartOrhestratorFunction(IDurableOrchestrationClient starter, MainOrhestrationConfig config, string instanceId)
        {
            //Check previous execution
            var activeInstance = await starter.GetStatusAsync(instanceId);

            if (activeInstance == null
            || activeInstance.RuntimeStatus == OrchestrationRuntimeStatus.Completed
            || activeInstance.RuntimeStatus == OrchestrationRuntimeStatus.Failed
            || activeInstance.RuntimeStatus == OrchestrationRuntimeStatus.Terminated)
            {
                await starter.StartNewAsync(FunctionsConstants.FuncNames.LegalHoldProcessingRunOrchestrator, instanceId, config);
            }
            else
            {
                this.log.LogInformation($"Function '{FunctionsConstants.FuncNames.LegalHoldProcessingRunOrchestrator}' still in progress. New instance of execution will not be started");
            }
        }

        private class MainOrhestrationConfig
        {
            public bool RunUserTrackingsActivation { get; set; }
            public bool RunUserTrackingsUpdate { get; set; }
        }
    }
}
