using Microsoft.SharePoint.Client.Utilities;
using Microsoft.Online.SharePoint.TenantAdministration;
using Microsoft.SharePoint.Client;
using SharePointAPI.Models;

namespace SharePointAPI
{
    /// <summary>
    /// Data parsing extensions
    /// </summary>
    internal static class DataExtensions
    {
        
        /// <summary>
        /// To DTO model from SharePoint(CSOM) User model
        /// </summary>
        /// <param name="siteProperties">CSOM User object</param>
        /// <returns></returns>
        public static ISPUserIdentity ToDTO(this User user)
        {
            return new SPUserIdentity
            {
                LoginName = user.LoginName,
                IsGroup = user.PrincipalType == PrincipalType.SecurityGroup
            };
        }
    }
}
