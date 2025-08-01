using System.Threading.Tasks;

namespace SharePointAPI
{
    /// <summary>
    /// Provides methods for getting access token to SharePoint Tenant
    /// Supports Azure AD App only permissions
    /// Based on MSAL.NET        
    /// </summary>
    public interface ISharePointAppOnlyAuthProvider
    {
        string TenantAdminUrl { get; }

        /// <summary>
        /// Gets access token to SharePoint tenant by domain of target url with predefined scopes
        /// </summary>
        /// <param name="targetUrl"></param>
        /// <returns></returns>
        Task<string> GetToken(string targetUrl);
    }
}