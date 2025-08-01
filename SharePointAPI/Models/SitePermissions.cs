using System.Collections.Generic;

namespace SharePointAPI.Models
{
    /// <inheritdoc cref="ISPSiteUsersMap"/>
    internal class SPSiteUsersMap : ISPSiteUsersMap
    {        
        public List<ISPUserIdentity> UserIdentities { get; set; }      
        public List<ISPUserIdentity> AdminIdentities { get; set; }
    }
}
