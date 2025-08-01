using LH.Data;
using LH.SecondaryFunctions.Constants;
using LH.Shared;

using Microsoft.Extensions.Options;
using SharePointAPI;
using System;
using System.Collections.Generic;

namespace LH.SecondaryFunctions.Services
{
    internal class ReportingService : IReportingService
    {
        private const string ReportName = "Users";

        private readonly IUserTrackingsDataService userTrackingsDataService;
        private readonly ISPFileUploadingService fileUploadingService;
        private readonly IReportFileGenerationService reportFileGenerationService;
        private readonly IUserTrackingDataParser userTrackingDataParser;
        private readonly ILoggerService<ReportingService> log;
        private readonly string reportingSiteUrl;

        public ReportingService(
            ILoggerService<ReportingService> log,
            IUserTrackingsDataService userTrackingsDataService,
            IReportFileGenerationService reportFileGenerationService,
            ISPFileUploadingService fileUploadingService,
            IOptions<ReportingSettings> options,
            IUserTrackingDataParser userTrackingDataParser)
        {
            this.userTrackingsDataService = userTrackingsDataService;
            this.fileUploadingService = fileUploadingService;
            this.reportFileGenerationService = reportFileGenerationService;
            this.reportingSiteUrl = options.Value.SiteUrl;
            this.userTrackingDataParser = userTrackingDataParser;
            this.log = log;
            this.log.Prefix = "REPORTING_OPERATIONS";
        }

        public string CreateReport(DateTime startDate, DateTime endDate)
        {
            this.log.LogInformation($"Report generation started. Report name: {ReportName}");
            var userTrackings = this.userTrackingsDataService.GetDataByDate(startDate, endDate);
            var data = this.userTrackingDataParser.ParseToTrackingReportData(userTrackings);

            this.log.LogInformation($"{data.Count} records loaded for '{ReportName}' report");

            var fileName = $"{startDate:dd MMM yyyy} - {endDate:dd MMM yyyy} {ReportName} ({DateTime.Now:dd MMM yyyy HH mm ss})";
            return GenerateAndUploadReport(data, fileName);
        }

        public string CreateReport(string UPN)
        {
            this.log.LogInformation($"Report generation started. Report name: {ReportName}");
            var userTrackings = this.userTrackingsDataService.GetDataByUPN(UPN);
            var data = this.userTrackingDataParser.ParseToTrackingReportData(userTrackings);
            this.log.LogInformation($"{data.Count} records loaded for '{ReportName}' report");

            var fileName = $"{UPN} {ReportName} ({DateTime.Now:dd MMM yyyy HH mm ss})";
            return GenerateAndUploadReport(data, fileName);
        }

        private string GenerateAndUploadReport<T>(List<T> data, string fileName) where T : class
        {
            var file = reportFileGenerationService.GenerateReportFile(data, ReportName, ReportingConstants.Map.UserTrackings);
            var fileLink = fileUploadingService.UploadFileToLibrary(file, this.reportingSiteUrl, ReportingConstants.SP.ReportFilesLibraryName, fileName);

            if (!string.IsNullOrEmpty(fileLink))
            {
                log.LogInformation($"Report '{fileName}' was uploaded. File link {fileLink}");
            }

            return fileLink;
        }
    }
}
