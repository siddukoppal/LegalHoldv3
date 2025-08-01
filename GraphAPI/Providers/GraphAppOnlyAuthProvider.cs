using Microsoft.Extensions.Options;
using Microsoft.Identity.Client;

using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace GraphAPI
{
    /// <inheritdoc cref="IGraphAppOnlyAuthProvider"/>
    public class GraphAppOnlyAuthProvider : IGraphAppOnlyAuthProvider
    {
        private readonly IConfidentialClientApplication application;
        private readonly string[] scopes = new string[] { "https://graph.microsoft.com/.default" };

        public GraphAppOnlyAuthProvider(IOptions<GraphAppOnlyOptions> options)
        {
            var opt = options.Value;

            this.application = ConfidentialClientApplicationBuilder
                .Create(opt.AppId)
                .WithTenantId(opt.TenantId)
                .WithCertificate(GetAppOnlyCertificate(opt.CertificateThumbprint))
                .Build();
        }

        public async Task AuthenticateRequestAsync(HttpRequestMessage request)
        {
            var authResult = await this.application
               .AcquireTokenForClient(this.scopes)
               .ExecuteAsync();

            // Add the access token in the Authorization header of the API request.
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", authResult.AccessToken);
        }


        private static X509Certificate2 GetAppOnlyCertificate(string thumbPrint)
        {
            X509Certificate2 appOnlyCertificate = null;
            using (X509Store certStore = new X509Store(StoreName.My, StoreLocation.CurrentUser))
            {
                var thumbprintVal = Regex.Replace(thumbPrint, @"[^\da-fA-F]", string.Empty).ToUpper();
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
    }
}
