using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using GraphAPI;

using LH.Functions.Models;

namespace LH.Functions
{
    internal class UserComplianceResourcesAccessService : IUserComplianceResourcesAccessService
    {
        private readonly IGraphAppOnlyGroupsService graphGroupsService;
        private readonly ISharePointSitesAccessInformationService sharePointSitesIdentitiesService;

        public UserComplianceResourcesAccessService(
            IGraphAppOnlyGroupsService graphGroupsService,
            ISharePointSitesAccessInformationService sharePointSitesIdentitiesService 
            )
        {
            this.graphGroupsService = graphGroupsService;
            this.sharePointSitesIdentitiesService = sharePointSitesIdentitiesService;
        }

        public async Task<UserResourcesAccessMap> GetUserResourcesAccessMap(IUserInfo user)
        {
            var spSitesAccess = sharePointSitesIdentitiesService.GetExtractedSharePointSitesAccessInformation();
            if (spSitesAccess == null)
            {                
                return null;
            }

            //All groups where user is owner or member
            var userGroups = await this.graphGroupsService.GetUserGroupsInfo(user.Id);
                //Teams groups where user is owner or member
                var teamsGroups = userGroups.Where(c => c.IsTeamsGroup).ToList();

            //Gets user security groups hierarchy (parent groups) by user security groups
            var securityGroupsHierarchy = await GetSecurityGroupsHierarchy(userGroups);

                //Get map of access to sp sites for user (without team sites with oob access for user)
                return ToTenantAccessMap(user, spSitesAccess, userGroups, securityGroupsHierarchy);
        }

        private UserResourcesAccessMap ToTenantAccessMap(
              IUserInfo user,
              List<SPSiteAccessInformation> spSitesInfo,
              List<IUserGroupInfo> groups,
              Dictionary<string, List<string>> userSecurityGroupsHierarchy)
        {
            var result = new UserResourcesAccessMap();
            result.Mailboxes = groups.Where(c => c.IsTeamsGroup).Select(c => c.Mail).ToList();

            //For hidden access checking
            var userSecurityGroupsParentsList = userSecurityGroupsHierarchy.SelectMany(c => c.Value).ToList();

            foreach (var spSite in spSitesInfo)
            {

                //user has explicit access
                var isExplicitUser = spSite.Users.Contains(user.UserPrincipalName.ToLowerInvariant());
                var isUserExplicitAdmin = spSite.AdminUsers.Contains(user.UserPrincipalName.ToLowerInvariant());

                //any member groups access
                var memberGroups = spSite.Groups
                   .Where(c => groups.Any(a => a.Id.Equals(c.Id, StringComparison.InvariantCultureIgnoreCase) && c.isGroupMembers == a.IsMember) ||
                               userSecurityGroupsParentsList.Any(s => s.Equals(c.Id, StringComparison.InvariantCultureIgnoreCase)));

                //any admin groups access
                var adminGroups = spSite.AdminGroups
                    .Where(c => groups.Any(a => a.Id.Equals(c.Id, StringComparison.InvariantCultureIgnoreCase) && c.isGroupMembers == a.IsMember) ||
                                userSecurityGroupsParentsList.Any(s => s.Equals(c.Id, StringComparison.InvariantCultureIgnoreCase)));

                //If has any kind of access
                if (isUserExplicitAdmin || isExplicitUser || memberGroups.Any() || adminGroups.Any())
                {
                    result.SPSites.Add(spSite.AbsoluteUrl);
                }
            }

            return result;
        }

        private async Task<Dictionary<string, List<string>>> GetSecurityGroupsHierarchy(List<IUserGroupInfo> groups)
        {
            var securityGroups = groups.Where(c => c.IsSecurityGroup).GroupBy(c => c.Id).Select(g => g.First()).ToList();
            var res = new Dictionary<string, List<string>>();
            foreach (var gr in securityGroups)
            {
                var parents = await this.graphGroupsService.GetGroupTransitiveParents(gr.Id);
                res.TryAdd(gr.Id, parents);
            }

            return res;
        }
    }
}


