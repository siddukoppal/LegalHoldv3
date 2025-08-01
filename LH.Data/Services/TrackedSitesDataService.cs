using System.Collections.Generic;
using System.Linq;

namespace LH.Data
{
    /// <inheritdoc cref="ITrackedSitesDataService"/>
    internal class TrackedSitesDataService : SQLServiceBase, ITrackedSitesDataService
    {

        public TrackedSitesDataService(LHContext context) : base(context) { }
       
        public List<string> GetTrackedSites()
        {
            return this.context.TrackedSites.Select(c => c.SiteUrl).ToList();
        }

        public void SetTrackedSite(string siteUrl)
        {
            if(!this.context.TrackedSites.Where(c => c.SiteUrl == siteUrl).Any())
            {
                this.context.TrackedSites.Add(new Models.TrackedSiteEntity { SiteUrl = siteUrl });
                this.SaveAllData();
            }            
        }
    }
}
