using System.Collections.Generic;

namespace GraphAPI.Models
{
    /// <inheritdoc cref="IGroupSitesUrls"/>
    internal class GroupSitesUrls : IGroupSitesUrls
    {
        public Dictionary<string, string> SiteUrlIdPairs { get; set; }
        public Dictionary<string, string> UnprocessedGroups { get; set; }

        public GroupSitesUrls()
        {
            SiteUrlIdPairs = new Dictionary<string, string>();
            UnprocessedGroups = new Dictionary<string, string>();
        }
    }
}
