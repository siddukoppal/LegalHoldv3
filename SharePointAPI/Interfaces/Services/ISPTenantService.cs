using System.Collections.Generic;

namespace SharePointAPI
{
    /// <summary>
    /// Provides methods for working with SharePoint Tenant
    /// </summary>
    public interface ISPTenantService
    {
        /// <summary>
        /// Gets personal site for user
        /// </summary>
        /// <param name="userPrincipalName">userPrincipalName</param>
        /// <returns></returns>
        string GetUserPersonalSite(string userPrincipalName);

        public List<string> GetAllTenantSitesByTemplate(string template);
    }
}