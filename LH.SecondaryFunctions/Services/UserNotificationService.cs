using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Azure.WebJobs.Host.Bindings;
using Microsoft.Extensions.Options;
using HtmlAgilityPack;
using GraphAPI;
using LH.Shared;

namespace LH.SecondaryFunctions
{
    /// <inheritdoc cref="IUserNotificationService"/> 
    internal class UserNotificationService : IUserNotificationService
    {
        private const string logPrefix = "REPORTING_USER_NOTIFICATION";
        private const string templateFolderPath = "Notifications";
        private const string genericErrorTemplateFile = "GenericError.html";
        private const string ReportingReportByDateCreatedFile = "Reporting_ReportByDateCreated.html";
        private const string ReportingReportByUPNCreatedFile = "Reporting_ReportByUPNCreated.html";
        private const string ErrorFunctionCrashedFile = "Error_FunctionCrashed.html";


        private readonly string functionDirectory;
        private readonly string sharedMailbox;
        private readonly string notificationGroupId;

        private readonly IGraphEmailService mailService;
        private readonly IGraphAppOnlyGroupsService graphAppOnlyGroupsService;
        private readonly ILoggerService<UserNotificationService> log;

        private List<string> recipients;

        public UserNotificationService(
            IOptions<ExecutionContextOptions> functionContextOptions,
            IOptions<NotificationSettings> notificationOptions,
            IGraphAppOnlyGroupsService graphAppOnlyGroupsService,
            IGraphEmailService mailService,
            ILoggerService<UserNotificationService> log)
        {
            this.functionDirectory = functionContextOptions.Value.AppDirectory;
            this.sharedMailbox = notificationOptions.Value?.SharedMailbox;
            this.notificationGroupId = notificationOptions.Value?.NotificationGroupId;
            this.mailService = mailService;
            this.graphAppOnlyGroupsService = graphAppOnlyGroupsService;

            this.log = log;
            this.log.Prefix = logPrefix;
        }

        public async Task SendGenericError(string text, string exceptionMessage)
        {
            try
            {
                var doc = GetHTMLTemplate(genericErrorTemplateFile);
                var body = GenerateGenericErrorMessageBody(text, exceptionMessage, doc);

                var mail = mailService.GetEmailCreationData;
                mail.Body = body;
                mail.From = this.sharedMailbox;
                mail.IsHTMLBody = true;
                mail.Subject = GetMailSubject(doc);
                mail.To = await GetRecipients();

                await mailService.SendMail(mail);
                log.LogInformation($"Error notification sent", text);
            }
            catch (Exception ex)
            {
                log.LogWarning(ex, $"Can't send error notification.", text);
            }
        }


        public async Task SendReportCreatedNotification(string mail, ReportRequest reportRequest, string reportLink)
        {
            try
            {
                HtmlDocument doc = new HtmlDocument();

                if (string.IsNullOrEmpty(reportRequest.UPN))
                {
                    doc = GetHTMLTemplate(ReportingReportByDateCreatedFile);
                }
                else
                {
                    doc = GetHTMLTemplate(ReportingReportByUPNCreatedFile);
                }

                //Teamplates                    
                var bodyTemplate = this.GetMailBody(doc);

                var body = bodyTemplate
                    .Replace("{{REQUESTER_NAME}}", reportRequest.UserDisplayName)
                    .Replace("{{START_DATE}}", reportRequest.StartDate.ToString("dd MMM yyyy"))
                    .Replace("{{END_DATE}}", reportRequest.EndDate.ToString("dd MMM yyyy"))
                    .Replace("{{UPN}}", reportRequest.UPN)
                    .Replace("{{DOC_LINK}}", reportLink);

                var mailData = mailService.GetEmailCreationData;
                mailData.Body = body;
                mailData.From = this.sharedMailbox;
                mailData.IsHTMLBody = true;
                mailData.Subject = GetMailSubject(doc);
                mailData.To = new List<string> { mail };

                await mailService.SendMail(mailData);
                log.LogInformation($"Notification about report creation was sent to '{mail}' mailbox.");
            }
            catch (Exception ex)
            {
                log.LogWarning(ex, $"Can't send report.");
            }
        }

        public async Task SendFunctionCrashedNotification(string functionName)
        {
            try
            {
                var doc = this.GetHTMLTemplate(ErrorFunctionCrashedFile);

                //Teamplates                    
                var bodyTemplate = this.GetMailBody(doc);
                var body = bodyTemplate.Replace("{{FUNCTIONNAME}}", functionName);

                var mailData = mailService.GetEmailCreationData;
                mailData.Body = body;
                mailData.From = this.sharedMailbox;
                mailData.IsHTMLBody = true;
                mailData.Subject = GetMailSubject(doc);
                mailData.To = await GetRecipients();

                await mailService.SendMail(mailData);
                log.LogInformation($"'FunctionCrashed' notification was sent");
            }
            catch (Exception ex)
            {
                log.LogWarning(ex, $"Can't 'FunctionCrashed' notification");
            }
        }


        #region Private Body generation methods

    
        private async Task<List<string>> GetRecipients()
        {
            if (this.recipients == null)
            {
                this.recipients = new List<string>();
                try
                {
                    var users = await this.graphAppOnlyGroupsService.GetGroupTransitiveMembers(this.notificationGroupId);

                    this.recipients.AddRange(users.Where(c => !string.IsNullOrEmpty(c.Mail)).Select(x => x.Mail));
                }
                catch (Exception ex)
                {
                    log.LogWarning(ex, $"Can't get recipients from azure group:{this.notificationGroupId}.");
                }
            }

            if (!this.recipients.Any())
            {
                throw new Exception($"No recipients found for notification");
            }

            return recipients;
        }

        private string GenerateGenericErrorMessageBody(string text, string errorMessage, HtmlDocument template)
        {
            //Templates                    
            var bodyTemplate = template.GetElementbyId("body-template").InnerHtml;

            var bodyContent = bodyTemplate
                .Replace("{{MSGTEXT}}", text)
                .Replace("{{MSGEXCEPTION}}", errorMessage);

            return bodyContent;
        }     

        private string GetMailSubject(HtmlDocument doc)
        {
            return doc.GetElementbyId("mail-subject").InnerText;
        }

        private string GetMailBody(HtmlDocument doc)
        {
            return doc.GetElementbyId("body-template").InnerHtml;
        }

        private HtmlDocument GetHTMLTemplate(string templateFileName)
        {
            var content = GetTemplateFileContent(templateFileName);
            var doc = new HtmlDocument();

            doc.LoadHtml(content);

            return doc;
        }

        private string GetTemplateFileContent(string templateFileName)
        {
            var filePath = Path.Combine(this.functionDirectory, templateFolderPath, templateFileName);
            var fileContent = File.ReadAllText(filePath);
            return fileContent;
        }

        #endregion
    }
}
