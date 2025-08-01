using System.Collections.Generic;

namespace GraphAPI
{
    /// <summary>
    /// Describes results of getting site urls by group ids
    /// </summary>
    public interface IGroupSitesUrls
    {
        /// <summary>
        /// Processed groups - site url: id pairs
        /// </summary>
        Dictionary<string, string> SiteUrlIdPairs { get; set; }

        /// <summary>
        /// Unprocessed groups - id: error message pairs
        /// </summary>
        Dictionary<string, string> UnprocessedGroups { get; set; }
    }
}