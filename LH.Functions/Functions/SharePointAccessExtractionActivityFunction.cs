using System;
using System.Threading.Tasks;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.DurableTask;
using LH.Shared;

namespace LH.Functions
{
    internal class SharePointAccessExtractionActivityFunction
    {

        private readonly ILoggerService<SharePointAccessExtractionActivityFunction> log;
        private readonly ISharePointSitesAccessInformationService sharePointSitesIdentitiesService;

        public SharePointAccessExtractionActivityFunction(
             ISharePointSitesAccessInformationService sharePointSitesIdentitiesService,
            ILoggerService<SharePointAccessExtractionActivityFunction> log)
        {
            this.log = log;
            this.log.Prefix = "SHAREPOINT_ACCESS_EXTRACTION_FUNCTION";
            this.sharePointSitesIdentitiesService = sharePointSitesIdentitiesService;
        }

        [FunctionName(FunctionsConstants.FuncNames.SharePointAccessExtractionActivity)]
        public async Task Run([ActivityTrigger] IDurableActivityContext context)
        {
            try
            {
                if (context.GetInput<string>() != FunctionsConstants.Instances.GlobalInstance)
                {
                    this.log.LogWarning("Legacy instance! Activity cancelled!");
                    return;
                }

                this.log.LogInformation("Start SharePoint sites access extraction!");
                await this.sharePointSitesIdentitiesService.RunSharePointSitesIdentitiesExtraction();
                this.log.LogInformation("SharePoint sites access extraction done!");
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
