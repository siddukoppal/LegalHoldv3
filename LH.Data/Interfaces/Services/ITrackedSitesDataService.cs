using System;
using System.Collections.Generic;

namespace LH.Data
{
    /// <summary>
    /// Provides methods for accessing sites to track
    /// </summary>
    public interface ITrackedSitesDataService : ISQLServiceBase
    {
        /// <summary>
        /// Get tracked sites urls
        /// </summary>
        List<string> GetTrackedSites();

        /// <summary>
        /// Sets tracked site in DB
        /// </summary>
        /// <param name="siteUrl"></param>
        void SetTrackedSite(string siteUrl);
    }
}