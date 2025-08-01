using System.Collections.Generic;
using System.Threading.Tasks;

namespace GraphAPI
{
    /// <summary>
    /// Provided methods for working with groups using Graph API
    /// </summary>
    public interface IGraphAppOnlyGroupsService
    {
        /// <summary>
        /// Gets team sites by AAD groups ids (groups assoiated with teams)
        /// </summary>
        /// <param name="groupsIds">List of group ids</param>
        /// <returns>Dictionary - key = group id , value = site absolute url</returns>
        Task<IGroupSitesUrls> GetGroupsSitesUrls(List<string> groupsIds);

        /// <summary>
        /// Gets AAD user information by user object id.
        /// </summary>
        /// <param name="userId">AAD user object id</param>
        /// <returns></returns>
        Task<List<IUserGroupInfo>> GetUserGroupsInfo(string userId);           

        /// <summary>
        /// Gets transitive members of AAD (security) group by group id
        /// </summary>
        /// <param name="groupId">AAD group id</param>
        /// <returns></returns>
        Task<List<IUserInfo>> GetGroupTransitiveMembers(string groupId);

        /// <summary>
        /// Gets transitive parents of AAD (security) group by group id
        /// </summary>
        /// <param name="groupId">AAD group id</param>
        /// <returns></returns>
        Task<List<string>> GetGroupTransitiveParents(string groupId);

        /// <summary>
        /// Returns all team groups ids from Azure AD 
        /// </summary>
        /// <returns></returns>
        Task<List<string>> GetAllTeamsGroupIds();


        /// <summary>
        /// Returns all team groups ids->displayName mapping from Azure AD 
        /// </summary>
        /// <returns></returns>
        Task<Dictionary<string, string>> GetAllTeamsGroupIdName();
    }
}