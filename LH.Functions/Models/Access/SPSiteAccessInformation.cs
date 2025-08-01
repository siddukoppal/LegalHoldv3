using System.Collections.Generic;

namespace LH.Functions.Models
{
    internal class SPSiteAccessInformation
    {
        /// <summary>
        /// SharePoint site Url
        /// </summary>
        public string AbsoluteUrl { get; set; }    
        /// <summary>
        /// Explicit user principal names with admin access
        /// </summary>
        public List<string> AdminUsers { get; set; }
        /// <summary>
        /// O365/Security groups with admin access
        /// </summary>
        public List<SPSiteAdGroupAccess> AdminGroups { get; set; }
        /// <summary>
        /// Explicit user principal names with access
        /// </summary>
        public List<string> Users { get; set;}
        /// <summary>
        /// O365/Security groups with access
        /// </summary>
        public List<SPSiteAdGroupAccess> Groups { get; set; }

        /// <summary>
        /// Is teams site
        /// </summary>
        public bool IsTeamsSite { get; set; }
    }
}
