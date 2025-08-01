using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GraphAPI;
using LH.Data;
using LH.Functions.Models;
using LH.Shared;

using Microsoft.Extensions.Caching.Memory;
using SharePointAPI;

namespace LH.Functions.Services
{
    internal class SharePointSitesAccessInformationService : ISharePointSitesAccessInformationService
    {
        private const string logPrefix = "SHAREPOINT_SITES_ACCESS_SERVICE";

        private static readonly string spAccessCacheKey = "SHAREPOINT_ACCESS_MAP";

        private readonly ISPSiteUsersService sPSitePermissionsReadingService;
        private readonly IGraphDirectoryRolesAppOnlyService graphDirectoryRolesAppOnlyService;
        private readonly IGraphAppOnlyGroupsService graphAppOnlyGroupsService;
        private readonly ITrackedSitesDataService trackedSitesDataService;
        private readonly ILoggerService<SharePointSitesAccessInformationService> log;
        private readonly IMemoryCache memoryCache;
        private readonly ISPTenantService sPTenantService;

        public SharePointSitesAccessInformationService(
            ISPSiteUsersService sPSitePermissionsReadingService,
            IGraphDirectoryRolesAppOnlyService graphDirectoryRolesAppOnlyService,
            IGraphAppOnlyGroupsService graphAppOnlyGroupsService,
            ITrackedSitesDataService trackedSitesDataService,
            ILoggerService<SharePointSitesAccessInformationService> log,
            ISPTenantService sPTenantService,
            IMemoryCache memoryCache)
        {
            this.sPSitePermissionsReadingService = sPSitePermissionsReadingService;
            this.graphAppOnlyGroupsService = graphAppOnlyGroupsService;
            this.trackedSitesDataService = trackedSitesDataService;
            this.graphDirectoryRolesAppOnlyService = graphDirectoryRolesAppOnlyService;
            this.log = log;
            this.log.Prefix = logPrefix;
            this.memoryCache = memoryCache;
            this.sPTenantService = sPTenantService;
        }

        public async Task RunSharePointSitesIdentitiesExtraction()
        {
            var allMap = new List<SPSiteAccessInformation>();
            this.log.LogInformation($"Selected sites base info loading started.");

            var sites = trackedSitesDataService.GetTrackedSites();

            var directoryRolesIds = await graphDirectoryRolesAppOnlyService.GetDirectoryRolesIds();
            var allTeamsGroupsIds = await graphAppOnlyGroupsService.GetAllTeamsGroupIds();
            var teamSitesUrlsRes = await graphAppOnlyGroupsService.GetGroupsSitesUrls(allTeamsGroupsIds);
            var teamSitesUrls = teamSitesUrlsRes.SiteUrlIdPairs;

            var oldPvtTeams = sPTenantService.GetAllTenantSitesByTemplate("TEAMCHANNEL#0");
            var modernPvtTeams = sPTenantService.GetAllTenantSitesByTemplate("TEAMCHANNEL#1");
            //var normalTeams = sPTenantService.GetAllTenantSitesByTemplate("STS");
           



            teamSitesUrlsRes.UnprocessedGroups.ToList().ForEach(p => this.log.LogWarning($"Can't retrieve site url for group:{p.Key}. Exception:{p.Value}"));

            this.log.LogInformation($"Tracked SharePoint sites for processing:{sites?.Count}");
            this.log.LogInformation($"Team SharePoint sites for processing:{teamSitesUrls?.Count}");
            this.log.LogInformation($"Old private team channel sites for processing:{oldPvtTeams?.Count}");
            this.log.LogInformation($"Modern private team channel sites for processing:{modernPvtTeams?.Count}");

            List<string> teamsSites = new List<string>();
            teamsSites.AddRange(teamSitesUrls.Keys);
            teamsSites.AddRange(oldPvtTeams);
            teamsSites.AddRange(modernPvtTeams);

            sites.AddRange(teamsSites);


            sites = sites.Distinct().ToList();
            this.log.LogInformation($"Distinct sites count:{sites?.Count}");
            this.log.LogInformation($"SharePoint sites users/groups identities loading started. It can take long time. Started at:{DateTime.Now}");
            var it = 0;

            foreach (var site in sites)
            {
                try
                {
                    var map = this.sPSitePermissionsReadingService.GetSiteUsersMap(site);
                    allMap.Add(Parse(site, map, directoryRolesIds, teamsSites));

                    it++;
                    if (it % 100 == 0)
                    {
                        this.log.LogInformation($"{it} SharePoint sites loaded.");
                    }
                }
                catch (Exception ex)
                {
                    this.log.LogWarning(ex, $"Can't retrieve user identities of site:{site}");
                }
            }

            var cacheEntryOptions = new MemoryCacheEntryOptions().SetSlidingExpiration(TimeSpan.FromDays(2));
            memoryCache.Set(spAccessCacheKey, allMap, cacheEntryOptions);

            this.log.LogInformation($"SharePoint sites users/groups identities loaded. Finished at:{DateTime.Now}");
        }

        public List<SPSiteAccessInformation> GetExtractedSharePointSitesAccessInformation()
        {
            if (memoryCache.TryGetValue<List<SPSiteAccessInformation>>(spAccessCacheKey, out var allMap))
            {
                return allMap;
            }
            else
            {
                return null;
            }
        }

        private SPSiteAccessInformation Parse(string siteUrl, ISPSiteUsersMap map, List<string> directoryRolesIds, List<string> teamsSites)
        {
            return new SPSiteAccessInformation
            {
                AbsoluteUrl = siteUrl,
                AdminUsers = ParseUsers(map.AdminIdentities).ToList(),
                AdminGroups = ParseO365Groups(map.AdminIdentities).Concat(ParseSecurityGroups(map.AdminIdentities, directoryRolesIds)).ToList(),
                Groups = ParseO365Groups(map.UserIdentities).Concat(ParseSecurityGroups(map.UserIdentities, directoryRolesIds)).ToList(),
                Users = ParseUsers(map.UserIdentities).ToList(),
                IsTeamsSite = teamsSites.Contains(siteUrl),
            };
        }
        private IEnumerable<string> ParseUsers(List<ISPUserIdentity> identities)
        {
            return identities
                .Where(c => !c.IsGroup && c.LoginName.StartsWith(SharePointContants.AadUserMembership))
                .Select(c => c.LoginName.Replace(SharePointContants.AadUserMembership, string.Empty).ToLowerInvariant());
        }
        private IEnumerable<SPSiteAdGroupAccess> ParseO365Groups(List<ISPUserIdentity> identities)
        {
            var o365adminIdentities = identities.Where(c => c.IsGroup && c.LoginName.StartsWith(SharePointContants.AadO365GroupMembership));

            foreach (var g in o365adminIdentities)
            {
                var isOwners = g.LoginName.EndsWith(SharePointContants.AadO365GroupOwnerPostfix);
                var id = g.LoginName
                    .Replace(SharePointContants.AadO365GroupMembership, string.Empty)
                    .Replace(SharePointContants.AadO365GroupOwnerPostfix, string.Empty);

                yield return new SPSiteAdGroupAccess
                {
                    Id = id,
                    isGroupMembers = !isOwners,
                    isSecurityGroup = false
                };
            }
        }
        private IEnumerable<SPSiteAdGroupAccess> ParseSecurityGroups(List<ISPUserIdentity> identities, List<string> directoryRolesIds)
        {
            var securityIdentities = identities
              .Where(c => c.IsGroup && c.LoginName.StartsWith(SharePointContants.AadSecurityGroupMembership) &&
                !directoryRolesIds.Where(d => c.LoginName.Contains(d)).Any());

            foreach (var g in securityIdentities)
            {
                yield return new SPSiteAdGroupAccess
                {
                    Id = g.LoginName.Replace(SharePointContants.AadSecurityGroupMembership, string.Empty).ToLowerInvariant(),
                    isSecurityGroup = true,
                    isGroupMembers = true
                };
            }

        }
    }
}
