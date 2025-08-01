using Microsoft.Extensions.Logging;

using System;
using System.IO;
using System.Net;
using static Microsoft.Graph.Constants;

namespace LH.Shared
{
    public class LoggerService<T> : ILoggerService<T>
    {
        private readonly ILogger<T> log;

        public string Prefix { private get; set; }

        public LoggerService(ILogger<T> baseLogger)
        {
            this.log = baseLogger;
        }


        public void LogInformation(string message)
        {
            SafelyLog(() => this.log.LogInformation(BuildMessage(message)));
        }

        public void LogInformation(string message, string userPrincipalName = null, int? recordId = null)
        {
            SafelyLog(() => this.log.LogInformation(BuildMessage(message, userPrincipalName, recordId)));
        }

        public void LogWarning(string message)
        {
            SafelyLog(() => this.log.LogWarning(BuildMessage(message)));
        }

        public void LogWarning(string message, string userPrincipalName = null, int? recordId = null)
        {
            SafelyLog(() => this.log.LogWarning(BuildMessage(message, userPrincipalName, recordId)));
        }

        public void LogWarning(Exception ex, string message, string userPrincipalName = null, int? recordId = null)
        {
            SafelyLog(() => this.log.LogWarning(ex, BuildMessage(message, userPrincipalName, recordId)));
        }

        public void LogError(string message)
        {
            SafelyLog(() => this.log.LogError(BuildMessage(message)));
        }

        public void LogError(string message, string userPrincipalName = null, int? recordId = null)
        {
            SafelyLog(() => this.log.LogError(BuildMessage(message, userPrincipalName, recordId)));
        }

        public void LogError(Exception ex, string message, string userPrincipalName = null, int? recordId = null)
        {
            SafelyLog(() => this.log.LogError(ex, BuildMessage(message, userPrincipalName, recordId)));
        }


        private string BuildMessage(string message)
        {
            return $"{this.Prefix?.TrimEnd('.')}. {message?.TrimEnd('.')}.";
        }

        private string BuildMessage(string message, string userPrincipalName = null, int? recordId = null)
        {
            var userDetails = userPrincipalName != null ? $"UPN: '{userPrincipalName}';" : string.Empty;
            var requestDetails = recordId != null ? $" record Id: '{recordId}';" : string.Empty;

            var data = !string.IsNullOrEmpty(userDetails) || !string.IsNullOrEmpty(requestDetails) ? $"Details:{userDetails}{requestDetails}" : string.Empty;

            return $"{this.Prefix?.TrimEnd('.')}. {message?.TrimEnd('.')}. {data}";
        }

        private void SafelyLog(Action action)
        {
            ExecuteWithAttempts(() =>
            {
                action();
            });
        }

        private void ExecuteWithAttempts(Action action)
        {
            int retriesTotal = 11;
            int exponentialBackoffBase = 2;
            var attempt = 1;
            do
            {
                try
                {
                    action();
                    break;
                }
                catch (Exception ex)
                {
                    if (attempt < retriesTotal)
                    {
                        var sleepTimeSeconds = (int)Math.Pow(exponentialBackoffBase, attempt);
                        attempt++;
                        System.Threading.Thread.Sleep(sleepTimeSeconds * 1000);
                        try
                        {
                            //logging without retries
                            this.log.LogWarning($"Awoken after retrying to log error {ex.Message} Retry attempt: {attempt}");
                        }
                        catch
                        { }
                    }
                    else
                    {
                        break;
                    }
                }
            } while (true);
        }

    }
}
