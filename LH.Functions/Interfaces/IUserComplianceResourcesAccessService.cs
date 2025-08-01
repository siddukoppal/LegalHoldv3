using System.Collections.Generic;
using System.Threading.Tasks;

using GraphAPI;
using LH.Functions.Models;
namespace LH.Functions
{
    internal interface IUserComplianceResourcesAccessService
    {     

        /// <summary>
        /// Gets user tenant access map (teams groups, team associated sites with customized user permissions,
        /// other sp sites (with teams sites with MS team access), user security groups hierarchy.
        /// </summary>
        /// <param name="user">Azure AD user info</param>
        /// <returns></returns>
        Task<UserResourcesAccessMap> GetUserResourcesAccessMap(IUserInfo user);
    }
}