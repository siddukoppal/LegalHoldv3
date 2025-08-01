using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

using Microsoft.SharePoint.Client;
using Microsoft.SharePoint.Client.UserProfiles;
using Microsoft.SharePoint.Client.Utilities;
using SharePointAPI.Models;

namespace SharePointAPI
{
    public class SPSiteUsersService : SharePointServiceBase, ISPSiteUsersService
    {
        public SPSiteUsersService(ISharePointAppOnlyAuthProvider provider) : base(provider) { }

        public ISPSiteUsersMap GetSiteUsersMap(string siteUrl)
        {
            return ExecuteWithAttempts(() =>
            {
                //var result = new SPSiteUsersMap();
                //using (var ctx = GetContext(siteUrl))
                //{
                //    var retrievalExpressions = new Expression<Func<User, object>>[] { u => u.LoginName, u => u.PrincipalType, u => u.IsSiteAdmin };
                //    var web = ctx.Web;
                //    ctx.Load(web.SiteUsers, u => u.Include(retrievalExpressions));
                //    ctx.Load(web.RoleAssignments, ac => ac.Include(a => a.RoleDefinitionBindings, a => a.Member));

                //    var usersWithDirectPermissions = web.SiteUsers.Where(u => web.RoleAssignments.Any(ra => ra.Member.LoginName == u.LoginName) || u.IsSiteAdmin);

                //    // Get all the users contained in SharePoint Groups
                //    ctx.Load(web.SiteGroups, sg => sg.Include(u => u.Users.Include(retrievalExpressions), u => u.LoginName));
                //    ctx.ExecuteQueryRetry();

                //    // Get all SharePoint groups that have been assigned access
                //    var usersWithGroupPermissions = new List<User>();
                //    foreach (var group in web.SiteGroups.Where(g => web.RoleAssignments.Any(ra => ra.Member.LoginName == g.LoginName)))
                //    {
                //        usersWithGroupPermissions.AddRange(group.Users);
                //    }

                //    // Merge the users with rights directly on the site level and those assigned rights through SharePoint Groups
                //    var allUsersWithPermissions = new List<User>(usersWithDirectPermissions.Count() + usersWithGroupPermissions.Count());
                //    allUsersWithPermissions.AddRange(usersWithDirectPermissions);
                //    allUsersWithPermissions.AddRange(usersWithGroupPermissions);

                //    return ParseMap(allUsersWithPermissions);

                //}
                var result = new SPSiteUsersMap();
                using (var ctx = GetContext(siteUrl))
                {
                    var retrievalExpressions = new Expression<Func<User, object>>[]
                    {
                         u => u.LoginName,
                         u => u.PrincipalType,
                         u => u.IsSiteAdmin
                    };

                    var web = ctx.Web;

                    ctx.Load(web.SiteUsers, u => u.Include(retrievalExpressions));
                    ctx.Load(web.RoleAssignments, ac => ac.Include(a => a.RoleDefinitionBindings, a => a.Member));
                    ctx.Load(web.SiteGroups, sg => sg.Include(g => g.Users.Include(retrievalExpressions), g => g.LoginName));
                    ctx.ExecuteQueryRetry();

                    var directPermissionUserLogins = web.RoleAssignments
                        .Where(ra => ra.Member is User)
                        .Select(ra => ra.Member.LoginName)
                        .ToHashSet();

                    var usersWithDirectPermissions = web.SiteUsers
                        .Where(u => directPermissionUserLogins.Contains(u.LoginName) || u.IsSiteAdmin)
                        .ToList();

                    var groupLoginsWithPermissions = web.RoleAssignments
                        .Where(ra => ra.Member is Group)
                        .Select(ra => ra.Member.LoginName)
                        .ToHashSet();

                    var usersWithGroupPermissions = web.SiteGroups
                        .Where(g => groupLoginsWithPermissions.Contains(g.LoginName))
                        .SelectMany(g => g.Users)
                        .ToList();

                    // Avoid duplicates if user is in multiple groups or has direct access
                    var allUsersWithPermissions = usersWithDirectPermissions
                        .Concat(usersWithGroupPermissions)
                        .GroupBy(u => u.LoginName)
                        .Select(g => g.First())
                        .ToList();

                    return ParseMap(allUsersWithPermissions);
                }
            });
        }
             

        private SPSiteUsersMap ParseMap(List<User> users)
        {
            var uniqueUsers = users.GroupBy(c => c.LoginName).Select(group => group.First());
            var map = new SPSiteUsersMap
            {
                AdminIdentities = uniqueUsers.Where(c => c.IsSiteAdmin).Select(c => c.ToDTO()).ToList(),
                UserIdentities = uniqueUsers.Where(c => !c.IsSiteAdmin).Select(c => c.ToDTO()).ToList()
            };

            return map;
        }
    }
}

