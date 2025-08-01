using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.SharePoint.Client;

namespace SharePointAPI
{
    internal static class ClientContextExtensions
    {
        private const int RetryCount = 9;
        private const int ExponentialBackoffBase = 2;
        public static async Task ExecuteQueryRetryAsync(this ClientRuntimeContext clientContext)
        {
            int retryCount = RetryCount;
            int backoffBase = ExponentialBackoffBase;
            int retryAttempts = 1;
            bool retry = false;
            ClientRequestWrapper wrapper = null;
            if (retryCount <= 0)
                throw new ArgumentException("Provide a retry count greater than zero.");

            // Do while retry attempt is less than retry count
            while (retryAttempts < retryCount)
            {
                try
                {
                    if (!retry)
                    {
                        await clientContext.ExecuteQueryAsync();
                        return;
                    }
                    else
                    {
                        // retry the previous request
                        if (wrapper != null && wrapper.Value != null)
                        {
                            await clientContext.RetryQueryAsync(wrapper.Value);
                            return;
                        }
                    }
                }
                catch (WebException ex)
                {
                    var customRetryIntervalSeconds = (int)Math.Pow(backoffBase, retryAttempts);

                    // Check if request was throttled - http status code 429
                    // Check is request failed due to server unavailable - http status code 503
                    if (ex.Response is HttpWebResponse response && (response.StatusCode == (HttpStatusCode)429 || response.StatusCode == (HttpStatusCode)503))
                    {
                        wrapper = (ClientRequestWrapper)ex.Data["ClientRequest"];
                        retry = true;

                        // Determine the retry after value - use the retry-after header when available
                        string retryAfterHeader = response.GetResponseHeader("Retry-After");
                        int retryAfterIntervalSeconds = 0;
                        if (!string.IsNullOrEmpty(retryAfterHeader))
                        {
                            Int32.TryParse(retryAfterHeader, out retryAfterIntervalSeconds);
                        }

                        // wait more than retry after if it's not first occurence
                        if (retryAfterIntervalSeconds < customRetryIntervalSeconds)
                            retryAfterIntervalSeconds = customRetryIntervalSeconds;

                        // Delay for the requested seconds
                        Thread.Sleep(retryAfterIntervalSeconds * 1000);

                        // Increase counters
                        retryAttempts++;
                    }
                    else
                    {
                            throw;
                    }
                }
            }
            throw new MaximumRetryAttemptedException($"Maximum retry attempts {retryCount}, has be attempted.");
        }

        public static void ExecuteQueryRetry(this ClientRuntimeContext clientContext)
        {
            int retryCount = RetryCount;
            int backoffBase = ExponentialBackoffBase;
            int retryAttempts = 1;
            bool retry = false;
            ClientRequestWrapper wrapper = null;
            if (retryCount <= 0)
                throw new ArgumentException("Provide a retry count greater than zero.");

            // Do while retry attempt is less than retry count
            while (retryAttempts < retryCount)
            {
                try
                {
                    if (!retry)
                    {
                        clientContext.ExecuteQuery();
                        return;
                    }
                    else
                    {
                        // retry the previous request
                        if (wrapper != null && wrapper.Value != null)
                        {
                            clientContext.RetryQuery(wrapper.Value);
                            return;
                        }
                    }
                }
                catch (WebException ex)
                {
                    // Check if request was throttled - http status code 429
                    // Check is request failed due to server unavailable - http status code 503
                    var customRetryIntervalSeconds = (int)Math.Pow(backoffBase, retryAttempts);

                    if (ex.Response is HttpWebResponse response && (response.StatusCode == (HttpStatusCode)429 || response.StatusCode == (HttpStatusCode)503))
                    {
                        wrapper = (ClientRequestWrapper)ex.Data["ClientRequest"];
                        retry = true;

                        int retryAfterIntervalSeconds = 0;
                        // Determine the retry after value - use the retry-after header when available
                        string retryAfterHeader = response.GetResponseHeader("Retry-After");
                        if (!string.IsNullOrEmpty(retryAfterHeader))
                        {
                            Int32.TryParse(retryAfterHeader, out retryAfterIntervalSeconds);
                        }

                        // wait more than retry after if it's not first occurence
                        if (retryAfterIntervalSeconds < customRetryIntervalSeconds)
                            retryAfterIntervalSeconds = customRetryIntervalSeconds;

                        // Delay for the requested seconds
                        Thread.Sleep(retryAfterIntervalSeconds * 1000);

                        // Increase counters
                        retryAttempts++;
                    }
                    else
                    {
                            throw;
                    }
                }
            }
            throw new MaximumRetryAttemptedException($"Maximum retry attempts {retryCount}, has been attempted.");
        }

        [Serializable]
        public class MaximumRetryAttemptedException : Exception
        {
            public MaximumRetryAttemptedException(string message) : base(message) { }
        }

    }
}
