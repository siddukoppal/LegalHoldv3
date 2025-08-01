using Microsoft.SharePoint.Client;

using System;
using System.Threading;
using System.Threading.Tasks;

namespace SharePointAPI
{
    public abstract class SharePointServiceBase
    {
        private const int retriesTotal = 2;
        private const int exponentialBackoffBase = 2;


        private static readonly TaskFactory taskFactory = new
            TaskFactory(CancellationToken.None,
                        TaskCreationOptions.None,
                        TaskContinuationOptions.None,
                        TaskScheduler.Default);

        private readonly ISharePointAppOnlyAuthProvider provider;
        public SharePointServiceBase(ISharePointAppOnlyAuthProvider provider)
        {
            this.provider = provider;
        }


        protected internal ClientContext GetContext(string targetUrl)
        {

            ClientContext clientContext = new ClientContext(targetUrl);
            //Infinity timeout
            clientContext.RequestTimeout = -1;
            clientContext.ExecutingWebRequest +=
              delegate (object oSender, WebRequestEventArgs webRequestEventArgs)
              {
                  var token = taskFactory.StartNew(() => provider.GetToken(targetUrl)).Unwrap().GetAwaiter().GetResult();
                  webRequestEventArgs.WebRequestExecutor.RequestHeaders["Authorization"] =
                      "Bearer " + token;
                  webRequestEventArgs.WebRequestExecutor.WebRequest.UserAgent = "DIAGEO|WMREPLY|LegalHold|1.0";
              };
            return clientContext;
        }

        protected T ExecuteWithAttempts<T>(Func<T> func)
        {
            var attempt = 1;
            do
            {
                try
                {
                    return func();
                }
                catch (Exception ex)
                {
                    if (attempt < retriesTotal)
                    {
                        var sleepTimeSeconds = (int)Math.Pow(exponentialBackoffBase, attempt);
                        attempt++;
                        System.Threading.Thread.Sleep(sleepTimeSeconds * 1000);
                    }
                    else
                    {
                        throw ex;
                    }
                }
            } while (true);
        }


        private void ExecuteWithAttempts(Action action)
        {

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
