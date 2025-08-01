using System;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using Microsoft.Extensions.Options;
using Microsoft.Identity.Client;

namespace SharePointAPI
{
    public class SharePointAppOnlyAuthProvider : ISharePointAppOnlyAuthProvider
    {
        private readonly IConfidentialClientApplication application;

        public string TenantAdminUrl { get; private set; }

        public SharePointAppOnlyAuthProvider(IOptionsSnapshot<SharePointAppOnlyOptions> options)
        {
            var opt = options.Value;
            this.TenantAdminUrl = opt.TenantAdminUrl;

            this.application = ConfidentialClientApplicationBuilder
                .Create(opt.AppId)
                .WithCertificate(GetAppOnlyCertificate(opt.CertificateThumbprint))
                .WithTenantId(opt.TenantId)
                .Build();
        }

        public Task<string> GetToken(string targetUrl)
        {
            var uri = new Uri(targetUrl);
            var scopes = GetScopes(uri.Host);

            return GetAccessToken(scopes);
        }

        private static X509Certificate2 GetAppOnlyCertificate(string thumbPrint)
        {
            X509Certificate2 appOnlyCertificate = null;
            using (X509Store certStore = new X509Store(StoreName.My, StoreLocation.CurrentUser))
            {
                var thumbprintVal = thumbPrint != null ? Regex.Replace(thumbPrint, @"[^\da-fA-F]", string.Empty).ToUpper() : "";
                certStore.Open(OpenFlags.ReadOnly);
                X509Certificate2Collection certCollection = certStore.Certificates.Find(X509FindType.FindByThumbprint, thumbprintVal, false);
                if (certCollection.Count > 0)
                {
                    appOnlyCertificate = certCollection[0];
                }
                certStore.Close();
                return appOnlyCertificate;
            }
        }

        private async Task<string> GetAccessToken(string[] scopes)
        {
            var authResult = await this.application
               .AcquireTokenForClient(scopes)
               .ExecuteAsync();
            return authResult.AccessToken;
        }

        private string[] GetScopes(string domain)
        {
            return new string[] { $"https://{domain}/.default" };
        }
    }
}



