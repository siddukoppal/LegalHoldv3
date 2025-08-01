using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using LH.Functions.Models;
using LH.Data;
using LH.Shared;

namespace LH.Functions
{
    internal class TrackSPsiteFunction
    {

        private readonly ILoggerService<TrackSPsiteFunction> log;
        private readonly ITrackedSitesDataService trackedSitesDataService;

        public TrackSPsiteFunction(
            ILoggerService<TrackSPsiteFunction> log,
            ITrackedSitesDataService trackedSitesDataService)
        {
            this.log = log;
            this.log.Prefix = "TRACK_SP_SITE_FUNCTION";
            this.trackedSitesDataService = trackedSitesDataService;
        }

        [FunctionName("TrackSPsiteFunction")]
        public async Task<IActionResult> Run(
            [HttpTrigger(AuthorizationLevel.Function,"post", Route = null)] HttpRequest req,
            ILogger log)
        {
            this.log.LogInformation($"Track sp site function triggered at: {DateTime.Now} by http trigger");
                       

            string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            var parameters = JsonConvert.DeserializeObject<TrackSpSiteFunctionParams>(requestBody);

            if (string.IsNullOrEmpty(parameters.WebUrl))
            {
                this.log.LogError("Parameters don't contain webUrl");
                throw new Exception("Parameters don't contain webUrl");
            }
            this.log.LogInformation($"SP site with url :{parameters.WebUrl} was requested for tracking through Site Design" +
                $" by {parameters.CreatorName} ({parameters.CreatorEmail}) at {parameters.CreatedTimeUTC}");

            this.trackedSitesDataService.SetTrackedSite(parameters.WebUrl);

            this.log.LogInformation($"SP site with url :{parameters.WebUrl} was added for tracking");

            return new OkResult();
        }
    }
}
