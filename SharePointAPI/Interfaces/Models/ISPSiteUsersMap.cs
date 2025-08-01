using System.Collections.Generic;

namespace SharePointAPI
{
    /// <summary>
    /// SharePoint Site user identities with assigned rights
    /// </summary>
    public interface ISPSiteUsersMap
    {
        /// <summary>
        /// List of identites with admin access
        /// </summary>
        List<ISPUserIdentity> AdminIdentities { get; set; }
        /// <summary>
        /// List of identities with non-admin access
        /// </summary>
        List<ISPUserIdentity> UserIdentities { get; set; }
    }
}