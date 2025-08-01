using System.Collections.Generic;

namespace LH.Functions.Models
{
    /// <summary>
    /// Tenant resources where user has access
    /// </summary>
    internal class UserResourcesAccessMap
    {
        /// <summary>
        /// list of teams groups mails where user has access
        /// </summary>
        public List<string> Mailboxes { get; set; }

        /// <summary>
        /// List of teams sites associated with some team and custom permissions for user
        /// </summary>
        public List<string> SPSites { get; set; }

        public UserResourcesAccessMap()
        {
            SPSites = new List<string>();
            Mailboxes = new List<string>();
        }
    }
}
