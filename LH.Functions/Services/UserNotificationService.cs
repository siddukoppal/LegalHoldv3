using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Azure.WebJobs.Host.Bindings;
using Microsoft.Extensions.Options;
using HtmlAgilityPack;
using GraphAPI;
using LH.Functions.Models;
using LH.Shared;

namespace LH.Functions
{
    /// <inheritdoc cref="IUserNotificationService"/> 
    internal class UserNotificationService : IUserNotificationService
    {
        private const string logPrefix = "USER_NOTIFICATION";
        private const string templateFolderPath = "Notifications";

        private const string failedUserTrackingOperation = "FailedUserTrackingOperation.html";

        private const string invalidUserTemplateFile = "InvalidUser.html";
        private const string underlicensedUserTemplateFile = "UnderlicensedUser.html";
        private const string genericErrorTemplateFile = "GenericError.html";
        private const string activationReportTemplateFile = "ActivationReport.html";
        private const string updateReportTemplateFile = "UpdateReport.html";        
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

        public Task SendActivationReport(int totalUserTrackings, List<UserTrackingProcessingResult> operationsList)
        {
            return SendReport(totalUserTrackings, operationsList, true);
        }

        public Task SendUpdateReport(int totalUserTrackings, List<UserTrackingProcessingResult> operationsList)
        {
            return SendReport(totalUserTrackings, operationsList, false);
        }

        public async Task SendFailedUserTrackingOperationNotification(string userPrincipalName, string reason)
        {
            try
            {
                var doc = GetHTMLTemplate(failedUserTrackingOperation);
                var body = GenerateFailedUserTrackingOperationBody(userPrincipalName, reason, doc);

                var mail = mailService.GetEmailCreationData;
                mail.Body = body;
                mail.From = this.sharedMailbox;
                mail.IsHTMLBody = true;
                mail.Subject = GetMailSubject(doc);
                mail.To = await GetRecipients();

                await mailService.SendMail(mail);
                log.LogInformation($"Start tracking failed notification sent", userPrincipalName);
            }
            catch (Exception ex)
            {
                log.LogWarning(ex, $"Can't send  tracking failed notification.", userPrincipalName);
            }
        }

        public async Task SendUnderlicensedUsersNotification(List<ValidUserTracking> validTrackRequests)
        {
            try
            {
                if (validTrackRequests == null || !validTrackRequests.Any())
                {
                    return;
                }

                var doc = GetHTMLTemplate(underlicensedUserTemplateFile);
                var body = GenerateUnderlicensedUsersBody(validTrackRequests, doc);

                await this.SendUsersNotification(doc, body);
            }
            catch (Exception ex)
            {
                log.LogWarning(ex, $"Can't send invalid users notification.");
            }
        }

        public async Task SendInvalidUsersNotification(List<InvalidUserTracking> invalidTrackRequests)
        {
            try
            {
                if (invalidTrackRequests == null || !invalidTrackRequests.Any())
                {
                    return;
                }

                var doc = GetHTMLTemplate(invalidUserTemplateFile);
                var body = GenerateFailedInvalidUsersBody(invalidTrackRequests, doc);

                await this.SendUsersNotification(doc, body);
            }
            catch (Exception ex)
            {
                log.LogWarning(ex, $"Can't send invalid users notification.");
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


         async Task SendUsersNotification(HtmlDocument mailHtmlTemplate, string mailBody)
        {
            try
            {
                var mail = mailService.GetEmailCreationData;
                mail.Body = mailBody;
                mail.From = this.sharedMailbox;
                mail.IsHTMLBody = true;
                mail.Subject = GetMailSubject(mailHtmlTemplate);
                mail.To = await GetRecipients();

                await mailService.SendMail(mail);
                log.LogInformation($"Invalid users notification has been sent");
            }
            catch (Exception ex)
            {
                log.LogWarning(ex, $"Can't send invalid users notification.");
            }
        }


        #region Private Body generation methods


        private async Task SendReport(int totalUserTrackings, List<UserTrackingProcessingResult> operationsList, bool isActivationReport)
        {
            try
            {
                var groups = operationsList.GroupBy(c => c);
                var totalDone = groups.Where(c => c.Key == UserTrackingProcessingResult.Done).FirstOrDefault()?.Count() ?? 0;
                var totalLitigation = groups.Where(c => c.Key == UserTrackingProcessingResult.Litigation).FirstOrDefault()?.Count() ?? 0;
                var totalSkipped = groups.Where(c => c.Key == UserTrackingProcessingResult.Skipped).FirstOrDefault()?.Count() ?? 0;
                var totalFailed = groups.Where(c => c.Key == UserTrackingProcessingResult.Failed).FirstOrDefault()?.Count() ?? 0;

                var doc = GetHTMLTemplate(isActivationReport ? activationReportTemplateFile : updateReportTemplateFile);

                //Teamplates                    
                var bodyTemplate = doc.GetElementbyId("body-template").InnerHtml;

                var body = bodyTemplate
                    .Replace("{{TOTALUSERTRACKINGS}}", totalUserTrackings.ToString())
                    .Replace("{{TOTALLITIGATION}}", totalLitigation.ToString())
                    .Replace("{{TOTALUSERTRACKINGSOPERATIONSDONE}}", totalDone.ToString())
                    .Replace("{{TOTALUSERTRACKINGSOPERATIONSSKIPPED}}", totalSkipped.ToString())
                    .Replace("{{TOTALUSERTRACKINGSOPERATIONSFAILED}}", totalFailed.ToString());

                var mail = mailService.GetEmailCreationData;
                mail.Body = body;
                mail.From = this.sharedMailbox;
                mail.IsHTMLBody = true;
                mail.Subject = GetMailSubject(doc);
                mail.To = await GetRecipients();

                await mailService.SendMail(mail);
                log.LogInformation(isActivationReport ? $"Activation operations report sent." : "Update operations report sent.");
            }
            catch (Exception ex)
            {
                log.LogWarning(ex, isActivationReport ? $"Activation operations report sending failed." : "Update operations report sending failed.");
            }
        }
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

        private string GenerateFailedUserTrackingOperationBody(string upn, string description, HtmlDocument template)
        {
            var bodyTemplate = template.GetElementbyId("body-template").InnerHtml;

            var bodyContent = bodyTemplate.
                Replace("{{DESCRIPTION}}", description).
                Replace("{{USERPRINCIPALNAME}}", upn);

            return bodyContent;
        }


        private string GenerateFailedInvalidUsersBody(List<InvalidUserTracking> invalidTrackRequests, HtmlDocument template)
        {
            var bodyTemplate = template.GetElementbyId("body-template").InnerHtml;
            var rowTemplate = template.GetElementbyId("invalid-users").InnerHtml;

            var usersContent = string.Join(string.Empty,
                    invalidTrackRequests.Select(c => rowTemplate
                        .Replace("{{UPN}}", c.Data.UserPrincipalName)
                        .Replace("{{USERNOTFOUND}}", c.UserNotFound.ToString())
                        .Replace("{{LICENSENOTAPPLIED}}", c.LicenseNotApplied.ToString()
                    )));

            var bodyContent = bodyTemplate.Replace("{{INVALIDUSERS}}", usersContent);

            return bodyContent;
        }

        private string GenerateUnderlicensedUsersBody(List<ValidUserTracking> validTrackRequests, HtmlDocument template)
        {
            var bodyTemplate = template.GetElementbyId("body-template").InnerHtml;
            var rowTemplate = template.GetElementbyId("invalid-users").InnerHtml;

            var usersContent = string.Join(string.Empty,
                    validTrackRequests.Select(c => rowTemplate
                        .Replace("{{UPN}}", c.Data.UserPrincipalName)
                        .Replace("{{LICENSE_TYPE}}", c.CurrentLicense
                    )));

            var bodyContent = bodyTemplate.Replace("{{INVALIDUSERS}}", usersContent);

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
