using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.Online.SharePoint.TenantAdministration;

namespace SharePointAPI
{
    public class SPTenantService : SharePointServiceBase, ISPTenantService
    {
        private readonly string tenantAdminUrl;
        public SPTenantService(ISharePointAppOnlyAuthProvider provider) : base(provider)
        {
            this.tenantAdminUrl = provider.TenantAdminUrl;
        }

        public string GetUserPersonalSite(string userPrincipalName)
        {
            return ExecuteWithAttempts(() =>
            {
                using (var ctx = GetContext(this.tenantAdminUrl))
                {
                    var tenant = new Tenant(ctx);
                    var site = tenant.GetPersonalSiteUrl(userPrincipalName);
                    ctx.ExecuteQueryRetry();

                    return site.Value;
                }
            });
        }
        public List<string> GetAllTenantSitesByTemplate(string template)
        {
            return ExecuteWithAttempts(() =>
            {
                using (var ctx = GetContext(tenantAdminUrl))
                {
                    var tenant = new Tenant(ctx);

                    var filter = new SPOSitePropertiesEnumerableFilter();

                    filter.Template = template;
                    filter.IncludeDetail = false;
                    filter.IncludePersonalSite = PersonalSiteFilter.Include;

                    var sites = new List<string>();
                    SPOSitePropertiesEnumerable sitesChunk;
                    do
                    {
                        sitesChunk = tenant.GetSitePropertiesFromSharePointByFilters(filter);
                        ctx.Load(sitesChunk);
                        ctx.ExecuteQueryRetry();

                        sites.AddRange(sitesChunk.Select(s => s.Url).ToList());
                        //Update index for new request
                        filter.StartIndex = sitesChunk.NextStartIndexFromSharePoint;

                    } while (!string.IsNullOrWhiteSpace(sitesChunk?.NextStartIndexFromSharePoint));

                    return sites;
                }
            });
        }

    }
}

