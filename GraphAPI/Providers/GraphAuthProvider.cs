using Microsoft.Extensions.Options;
using Microsoft.Identity.Client;

using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security;
using System.Threading.Tasks;

namespace GraphAPI
{
    public class GraphAuthProvider : IGraphAuthProvider
    {
        private readonly IPublicClientApplication application;
        private readonly string[] scopes;
        private readonly SecureString password;
        private readonly string loginName;


        public GraphAuthProvider(IOptions<GraphUserPasswordOptions> options)
        {
            var opt = options.Value;            

            this.application = PublicClientApplicationBuilder.Create(opt.AppId)
                .WithTenantId(opt.TenantId)
                .Build();

            this.scopes = opt.Scopes;
            this.loginName = opt.LoginName;
            this.password = opt.Password;
        }


        public async Task AuthenticateRequestAsync(HttpRequestMessage request)
        {
            var accounts = await this.application.GetAccountsAsync();

            AuthenticationResult result;
            if (accounts.Any())
            {

                result = await this.application.AcquireTokenSilent(scopes, accounts.FirstOrDefault())
                                  .ExecuteAsync();
            }
            else
            {
                try
                {


                    result = await this.application
                        .AcquireTokenByUsernamePassword(this.scopes, this.loginName, this.password)
                                     .ExecuteAsync();
                }
                catch (MsalServiceException)
                {
                    throw;
                }

                catch (MsalClientException ex) when (ex.ErrorCode == "unknown_user_type")
                {
                    // Message = "Unsupported User Type 'Unknown'. Please see https://aka.ms/msal-net-up"
                    // The user is not recognized as a managed user, or a federated user. Azure AD was not
                    // able to identify the IdP that needs to process the user
                    throw new ArgumentException("U/P: Wrong username", ex);
                }
                catch (MsalClientException ex) when (ex.ErrorCode == "user_realm_discovery_failed")
                {
                    // The user is not recognized as a managed user, or a federated user. Azure AD was not
                    // able to identify the IdP that needs to process the user. That's for instance the case
                    // if you use a phone number
                    throw new ArgumentException("U/P: Wrong username", ex);
                }
                catch (MsalClientException ex) when (ex.ErrorCode == "unknown_user")
                {
                    // the username was probably empty
                    // ex.Message = "Could not identify the user logged into the OS. See https://aka.ms/msal-net-iwa for details."
                    throw new ArgumentException("U/P: Wrong username", ex);
                }
                catch (Exception ex)
                {
                    throw ex;
                }
            }

            // Add the access token in the Authorization header of the API request.
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", result.AccessToken);
        }
    }
}
