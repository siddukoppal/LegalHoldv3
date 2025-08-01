using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Xml;
using Newtonsoft.Json.Linq;
using LH.SecondaryFunctions.Constants;
using Microsoft.Extensions.Options;
using GraphAPI;
using LH.Shared;

namespace LH.SecondaryFunctions.Functions
{
    internal class ReportingFunction
    {
        private readonly ILoggerService<ReportingFunction> log;

        private readonly IGraphAppOnlyUserService graphAppOnlyUser;
        private readonly IReportingService reportingService;
        private readonly ReportingSettings reportingOptions;
        private readonly IUserNotificationService userNotificationService;

        public ReportingFunction(

            IGraphAppOnlyUserService graphAppOnlyUser,
            IOptions<ReportingSettings> options,
            IReportingService reportingService,
            IUserNotificationService userNotificationService,
            ILoggerService<ReportingFunction> log)
        {

            this.graphAppOnlyUser = graphAppOnlyUser;
            this.reportingService = reportingService;
            this.reportingOptions = options.Value;
            this.userNotificationService = userNotificationService;
            this.log = log;
            this.log.Prefix = "REPORTING_FUNCTION";
        }

        [FunctionName("ReportingFunction")]
        public async Task Run(
            [HttpTrigger(AuthorizationLevel.Function, "post", Route = null)] HttpRequest req,
            ILogger log)
        {
            try
            {
                log.LogInformation($"ReportingFunction triggered at {DateTime.UtcNow} by SharePoint remote event receiver.");

                string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
                var reportRequest = this.ParseBody(requestBody);

                var reportLink = string.Empty;
                try
                {
                    if (string.IsNullOrEmpty(reportRequest.UPN))
                    {
                        log.LogInformation($"Create and upload 'Users' report into SP by range: {reportRequest?.StartDate} - {reportRequest?.EndDate}");
                        reportLink = this.reportingService.CreateReport(reportRequest.StartDate, reportRequest.EndDate);
                    }
                    else
                    {
                        log.LogInformation($"Create and upload 'Users' report into SP by UPN: {reportRequest.UPN}");
                        reportLink = this.reportingService.CreateReport(reportRequest.UPN);
                    }

                }
                catch (Exception ex)
                {
                    this.log.LogError(ex, "'Users' report generation and upload has been failed.");
                }

                // send notification
                var recipient = await this.graphAppOnlyUser.GetUserOnly(reportRequest.UserLoginName);

                if (recipient != null)
                {
                    await this.userNotificationService.SendReportCreatedNotification(recipient.Mail, reportRequest, reportLink);
                }
                else
                {
                    this.log.LogWarning($"User with principal name '{reportRequest.UserLoginName}' ({reportRequest.UserDisplayName}) was not found in AAD. Notification about report generations will be skipped!");
                }
            }
            catch (Exception ex)
            {
                await this.userNotificationService.SendFunctionCrashedNotification(nameof(ReportingFunction));
                this.log.LogError(ex, "Function crashed");
                throw;
            }
        }

        private ReportRequest ParseBody(string requestBody)
        {
            var xml = new XmlDocument();
            xml.LoadXml(requestBody);
            XmlElement xRoot = xml.DocumentElement;

            var reportRequest = new ReportRequest();

            // parse list item props
            var propsNodes = xRoot.GetElementsByTagName("a:KeyValueOfstringanyType");
            if (propsNodes.Count > 0)
            {

                foreach (XmlNode childnode in propsNodes)
                {
                    if (childnode.FirstChild.InnerText == ReportingConstants.SP.StartDateReportField && !string.IsNullOrEmpty(childnode.LastChild.InnerText))
                    {
                        reportRequest.StartDate = DateTime.Parse(childnode.LastChild.InnerText);
                    }

                    if (childnode.FirstChild.InnerText == ReportingConstants.SP.EndDateReportField && !string.IsNullOrEmpty(childnode.LastChild.InnerText))
                    {
                        reportRequest.EndDate = DateTime.Parse(childnode.LastChild.InnerText);
                    }

                    if (childnode.FirstChild.InnerText == ReportingConstants.SP.UPNReportField)
                    {
                        reportRequest.UPN = childnode.LastChild.InnerText.Trim();
                    }
                }
            }
            else
            {
                throw new Exception($"Can't parse parameters from event receiver. 'a:KeyValueOfstringanyTypes' elements not found in {requestBody}");
            }

            var eventPropsNodes = xRoot.GetElementsByTagName("ItemEventProperties");
            if (eventPropsNodes.Count > 0)
            {
                var eventProps = eventPropsNodes[0];
                var jsonObj = JObject.Parse(JsonConvert.SerializeXmlNode(eventProps));
                var props = jsonObj["ItemEventProperties"].Value<JObject>();

                reportRequest.CurrentUserId = props["CurrentUserId"].Value<string>();
                reportRequest.SPUserLoginName = props["UserLoginName"].Value<string>();
                reportRequest.UserDisplayName = props["UserDisplayName"].Value<string>();
            }
            else
            {
                throw new Exception($"Can't parse parameters from event receiver. 'ItemEventProperties' elements not found in {requestBody}");
            }


            this.log.LogInformation($"Request parameters: {JsonConvert.SerializeObject(reportRequest)}");

            return reportRequest;
        }
    }
}
