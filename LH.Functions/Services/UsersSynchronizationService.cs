using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using CsvHelper;
using CsvHelper.Configuration;

using GraphAPI;

using LH.Data;
using LH.Functions.Models;
using LH.Shared;

using Microsoft.Extensions.Options;

namespace LH.Functions.Services
{
    internal class UsersSynchronizationService : IUsersSynchronizationService
    {
        private const int requestAttempts = 5;
        private const int delayBetweenAttempts = 10000;

        private readonly ILoggerService<UsersSynchronizationService> log;
        private readonly IGraphEmailService mailService;
        private readonly IUserTrackingsDataService userTrackingsDataService;
        private readonly UsersSynchronizationSettings trackingFunctionsOptions;
        private readonly IUserNotificationService userNotificationService;
        private readonly ISettingsDataService settingsDataService;
        private readonly ITrackingStatuses trackingStatuses;

        public UsersSynchronizationService(
            IGraphEmailService mailService,
            ILoggerService<UsersSynchronizationService> log,
            IUserTrackingsDataService userTrackingsDataService,
            IOptionsSnapshot<UsersSynchronizationSettings> trackingFunctionsOptions,
            ISettingsDataService settingsDataService,
            IUserNotificationService userNotificationService,
            ITrackingStatuses trackingStatuses)
        {
            this.log = log;
            this.log.Prefix = "USERS_SYNCHRONIZATION_SERVICE";
            this.trackingFunctionsOptions = trackingFunctionsOptions.Value;
            this.mailService = mailService;
            this.userTrackingsDataService = userTrackingsDataService;
            this.userNotificationService = userNotificationService;
            this.settingsDataService = settingsDataService;
            this.trackingStatuses = trackingStatuses;
        }

        public async Task SyncUsersForTracking()
        {
            try
            {
                var startExecutionTime = DateTime.UtcNow;
                var lastSyncTime = settingsDataService.GetServiceNowLastSyncTime() ?? startExecutionTime.AddDays(-1);

                var attachment = await GetInputUserPrincipalNamesAttachment(lastSyncTime, startExecutionTime);

                if (attachment == null)
                {
                    log.LogWarning($"Can't find message with special attachment for particular period. User syncnhronization will be skipped!");

                    this.settingsDataService.SetServiceNowLastSyncTime(startExecutionTime);
                    log.LogInformation($"Last synchronization DateTime updated! Value:{startExecutionTime}");

                    //  await this.userNotificationService.SendGenericError("Loading control file from mailbox", "Message with special attachment not found");

                    return;
                }

                List<TrackedUserCSVRecord> emailData = ExtractUserPrincipalNames(attachment);
                log.LogInformation($"{emailData.Count()} users read from control file: ${string.Join(";", emailData.Select(m => m.UserPrincipaName))}.");


                var allUserTrackings = userTrackingsDataService.GetAllUserTrackingsBaseData();

                // reopen closed and close missing cases
                foreach (var userTracking in allUserTrackings)
                {
                    try
                    {
                        var found = emailData.Where(u => u.UserPrincipaName.Equals(userTracking.UserPrincipalName, StringComparison.InvariantCultureIgnoreCase)).Any();

                        if (found)
                        {
                            if (userTracking.Status == trackingStatuses.Closed || userTracking.Status == trackingStatuses.Closing)
                            {
                                userTrackingsDataService.SetUserTrackingRestartStatus(userTracking.Id);
                                log.LogInformation($"User tracking restart requested", userTracking.UserPrincipalName, userTracking.Id);
                            }
                        }

                        if (!found && userTracking.Status != trackingStatuses.Closed && userTracking.Status != trackingStatuses.Closing)
                        {
                            // user is in DB but not in SN email - closing the case

                            // TODO: User closing temporarily disabled due to client request (!!!)

                            //userTrackingsDataService.SetUserTrackingClosingStatus(userTracking.Id);

                            log.LogInformation($"User tracking closing requested (but skipped)", userTracking.UserPrincipalName, userTracking.Id);
                        }
                    }
                    catch (Exception ex)
                    {
                        log.LogWarning(ex, "Can't synchronize user tracking with users", userTracking?.UserPrincipalName, userTracking?.Id);
                        await this.userNotificationService.SendGenericError($"Can't synchronize user tracking with users. {userTracking?.UserPrincipalName}", ex.Message);
                    }
                }

                // apply new ones and update date range in old ones
                foreach (var emailLine in emailData)
                {
                    try
                    {
                        DateTime startDateRes;
                        DateTime endDateRes;

                        DateTime.TryParse(emailLine.CaseStartDate, out startDateRes);
                        DateTime.TryParse(emailLine.CaseEndDate, out endDateRes);

                        DateTime? startDate = null;
                        if (!startDateRes.Equals(DateTime.MinValue))
                        {
                            startDate = startDateRes;
                        }
                        DateTime? endDate = null;
                        if (!endDateRes.Equals(DateTime.MinValue))
                        {
                            endDate = endDateRes;
                        }

                        var found = allUserTrackings.Where(u => u.UserPrincipalName.Equals(emailLine.UserPrincipaName, StringComparison.InvariantCultureIgnoreCase)).Any();
                        if (!found)
                        {
                            userTrackingsDataService.CreateNewTracking(emailLine.UserPrincipaName, startDate, endDate);
                            log.LogInformation($"New user tracking requested", emailLine.UserPrincipaName);
                        }
                        else
                        {
                            int id = allUserTrackings.Where(u => u.UserPrincipalName.Equals(emailLine.UserPrincipaName, StringComparison.InvariantCultureIgnoreCase)).First().Id;
                            userTrackingsDataService.SetUserTrackingDates(id, startDate, endDate);
                        }
                    }
                    catch (Exception ex)
                    {
                        log.LogWarning(ex, "Can't process new user tracking request", emailLine.UserPrincipaName);
                    }
                }

                settingsDataService.SetServiceNowLastSyncTime(startExecutionTime);
                log.LogInformation($"Last synchronization DateTime updated! Value:{startExecutionTime}");

            }
            catch (Exception ex)
            {
                await this.userNotificationService.SendGenericError("Users synchronization", ex.Message);
            }
        }

        private async Task<byte[]> GetInputUserPrincipalNamesAttachment(DateTime since, DateTime until)
        {
            var attempt = 0;
            do
            {
                try
                {
                    this.log.LogInformation($"Getting attachment named {this.trackingFunctionsOptions.MailAttachmentName} from {this.trackingFunctionsOptions.Sender} since {since} until {until}.");
                    var attachment = await mailService.GetLatestSpecificAttachment(since, until, this.trackingFunctionsOptions.MailAttachmentName, this.trackingFunctionsOptions.Sender);

                    if (attachment != null)
                    {
                        this.log.LogInformation($"Attachment content retrieved from message {attachment.MessageId} received at '{attachment.ReceivedDateTime}'!");

                        return attachment.ContentBytes;
                    }

                    this.log.LogWarning($"No special attachments found during '{since}' - '{until}' period. New users requests processing will be skipped!");

                    return null;
                }
                catch (Exception ex)
                {
                    if (attempt >= requestAttempts)
                    {
                        throw;
                    }

                    this.log.LogWarning(ex, "Attempt of mail attachment retrieving failed");
                    attempt++;
                    System.Threading.Thread.Sleep(delayBetweenAttempts);
                }
            } while (true);
        }

        private List<TrackedUserCSVRecord> ExtractUserPrincipalNames(byte[] attachmentContent)
        {
            var users = new List<TrackedUserCSVRecord>();

            using (var stream = new MemoryStream(attachmentContent))
            {
                if (stream != null)
                {
                    var csvConfig = new CsvConfiguration(CultureInfo.InvariantCulture)
                    {
                        HasHeaderRecord = true,
                        Delimiter = ",",
                    };

                    using (CsvReader csvReader = new CsvReader(new StreamReader(stream), csvConfig))
                    {
                        try
                        {
                            users = csvReader.GetRecords<TrackedUserCSVRecord>()
                                .Where(c => !string.IsNullOrEmpty(c.UserPrincipaName.Trim()))
                                .GroupBy(c => c.UserPrincipaName)
                                .Select(gr => gr.First())
                                .ToList();
                        }
                        catch
                        {
                            users = csvReader.GetRecords<TrackedUserCSVRecordOld>()
                         .Where(c => !string.IsNullOrEmpty(c.UserPrincipaName.Trim()))
                         .GroupBy(c => c.UserPrincipaName)
                         .Select(gr => new TrackedUserCSVRecord { UserPrincipaName = gr.First().UserPrincipaName, CaseStartDate = null, CaseEndDate = null })
                         .ToList();
                        }
                    }
                }
            }

            return users;
        }
    }
}
