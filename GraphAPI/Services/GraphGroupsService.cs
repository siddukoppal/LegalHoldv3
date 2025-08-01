using System.Net;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.Graph;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using GraphAPI.Models;
using System;

namespace GraphAPI
{
    internal class GraphGroupsService : IGraphAppOnlyGroupsService
    {
        private const string groupFields = "id,displayName,resourceProvisioningOptions,mailEnabled,securityEnabled,mail";
        private const string userFields = "id,userPrincipalName,displayName,mail";

        private readonly IGraphServiceClient client;
        //private readonly IGraphServiceClient betaClient;

        public GraphGroupsService(IGraphAppOnlyClientProvider provider)
        {
            client = provider.Client;
            //betaClient = provider.BetaClient;
        }

        #region Public Methods
        public async Task<List<IUserGroupInfo>> GetUserGroupsInfo(string userId)
        {
            var ownerShip = await GetUserOwnership(userId);
            var memberShip = await GetUserMembership(userId);
            return MergeGroups(memberShip, ownerShip);
        }

        public async Task<List<string>> GetGroupTransitiveParents(string groupId)
        {
            var results = new List<string>();
            var groupPage = await this.client.Groups[groupId].TransitiveMemberOf.Request().Select("id").GetAsync();

            while (groupPage.Count > 0)
            {
                results.AddRange(groupPage.Select(c => c.Id));

                if (groupPage.NextPageRequest != null)
                {
                    groupPage = await groupPage.NextPageRequest.GetAsync();
                }
                else
                {
                    break;
                }
            }

            return results;
        }

        public async Task<List<IUserInfo>> GetGroupTransitiveMembers(string groupId)
        {

            var results = new List<DirectoryObject>();

            if (string.IsNullOrEmpty(groupId))
                return ParseUsers(results);

            var ownersPage = await this.client.Groups[groupId].TransitiveMembers.Request().Select(userFields).GetAsync();

            while (ownersPage.Count > 0)
            {
                results.AddRange(ownersPage);

                if (ownersPage.NextPageRequest != null)
                {
                    ownersPage = await ownersPage.NextPageRequest.GetAsync();
                }
                else
                {
                    break;
                }
            }

            return ParseUsers(results);
        }

        public async Task<List<string>> GetAllTeamsGroupIds()
        {
            var results = new List<string>();

            var request = this.client.Groups.Request()
                .Filter("resourceProvisioningOptions/Any(x:x eq 'Team')")
                .Select("id,displayName");


            var groups = await request.GetAsync();

            while (groups.Count > 0)
            {
                results.AddRange(groups.Select(c => c.Id));

                if (groups.NextPageRequest != null)
                {
                    groups = await groups.NextPageRequest.GetAsync();
                }
                else
                {
                    break;
                }
            }

            return results;
        }

        public async Task<Dictionary<string, string>> GetAllTeamsGroupIdName()
        {
            var results = new List<KeyValuePair<string, string>>();

            var request = this.client.Groups.Request()
                .Filter("resourceProvisioningOptions/Any(x:x eq 'Team')")
                .Select("id,displayName");


            var groups = await request.GetAsync();

            while (groups.Count > 0)
            {
                results.AddRange(groups.Select(c => new KeyValuePair<string, string>(c.Id, c.DisplayName)));

                if (groups.NextPageRequest != null)
                {
                    groups = await groups.NextPageRequest.GetAsync();
                }
                else
                {
                    break;
                }
            }

            return results.ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
        }

        public async Task<IGroupSitesUrls> GetGroupsSitesUrls(List<string> groupsIds)
        {
            var results = new GroupSitesUrls();
            var pages = groupsIds.SplitList();

            foreach (var p in pages)
            {
                var requestsMap = new Dictionary<string, string>();
                var batchRequestContent = new BatchRequestContent();
                foreach (var groupId in p)
                {
                    var requestBuilder = this.client.Groups[groupId].Sites;
                    var url = requestBuilder.AppendSegmentToRequestUrl("root/weburl");
                    var siteRequest = new GroupSitesCollectionRequestBuilder(url, this.client).Request();
                    requestsMap.Add(batchRequestContent.AddBatchRequestStep(siteRequest), groupId);
                }

                var batchRes = await this.client.Batch.Request().PostAsync(batchRequestContent);

                foreach (var requestId in requestsMap.Keys)
                {
                    try
                    {
                        var siteResp = await batchRes.GetResponseByIdAsync<JToken>(requestId);
                        var siteUrl = siteResp.Value<string>("value");
                        results.SiteUrlIdPairs.TryAdd(siteUrl.ToLowerInvariant(), requestsMap[requestId]);
                    }
                    catch (Exception ex)
                    {
                        results.UnprocessedGroups.TryAdd(requestId, ex.Message);
                    }
                }
            }

            return results;
        }

        #endregion

        #region Private Methods

        private async Task<List<IUserGroupInfo>> GetUserOwnership(string userId)
        {
            var results = new List<DirectoryObject>();
            var ownership = await this.client.Users[userId].OwnedObjects.Request().Select(groupFields).GetAsync();

            while (ownership.Count > 0)
            {
                results.AddRange(ownership);

                if (ownership.NextPageRequest != null)
                {
                    ownership = await ownership.NextPageRequest.GetAsync();
                }
                else
                {
                    break;
                }
            }

            return ParseGroups(results, true);
        }

        private async Task<List<IUserGroupInfo>> GetUserMembership(string userId)
        {
            var results = new List<DirectoryObject>();
            var membership = await this.client.Users[userId].MemberOf.Request().Select(groupFields).GetAsync();

            while (membership.Count > 0)
            {
                results.AddRange(membership);

                if (membership.NextPageRequest != null)
                {
                    membership = await membership.NextPageRequest.GetAsync();
                }
                else
                {
                    break;
                }
            }

            return ParseGroups(results, false);
        }

        private List<IUserGroupInfo> ParseGroups(List<DirectoryObject> objects, bool ownerAccess)
        {
            var groups = objects.Where(c => c.GetType() == typeof(Group)).Select(x => (Group)x).ToList();
            return groups.ConvertAll<IUserGroupInfo>(o => new UserGroupInfo
            {
                Id = o.Id,
                DisplayName = o.DisplayName,
                IsOwner = ownerAccess,
                Mail = o.Mail,
                IsSecurityGroup = o.MailEnabled != true && o.SecurityEnabled == true,
                IsMember = !ownerAccess,
                IsTeamsGroup = o.AdditionalData.ContainsKey("resourceProvisioningOptions") &&
                         JsonConvert.DeserializeObject<List<string>>(o.AdditionalData["resourceProvisioningOptions"].ToString()).Contains("Team")
            });
        }

        private List<IUserInfo> ParseUsers(List<DirectoryObject> objects)
        {
            var groups = objects.Where(c => c.GetType() == typeof(User)).Select(x => (User)x).ToList();
            return groups.ConvertAll<IUserInfo>(o => new UserInfo
            {
                Id = o.Id,
                DisplayName = o.DisplayName,
                UserPrincipalName = o.UserPrincipalName,
                Mail = o.Mail
            });
        }

        private List<IUserGroupInfo> MergeGroups(List<IUserGroupInfo> memberGroups, List<IUserGroupInfo> ownerGroups)
        {
            var results = new List<IUserGroupInfo>();
            results.AddRange(memberGroups);

            foreach (var o in ownerGroups)
            {
                var found = results.Where(c => c.Id == o.Id).FirstOrDefault();
                if (found == null)
                {
                    //is owner only
                    results.Add(o);
                }
                else
                {
                    //is owner and member
                    found.IsOwner = true;
                }
            }

            return results;
        }

        #endregion
    }
}
