using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.Graph;
using GraphAPI.Models;


namespace GraphAPI
{
    internal class GraphUserService : IGraphAppOnlyUserService
    {
        private readonly IGraphServiceClient client;

        private const string withLicenseFields = "id,userPrincipalName,displayName,mail,assignedLicenses";
        private const string minimalFields = "id,userPrincipalName,displayName,mail";

        public GraphUserService(IGraphAppOnlyClientProvider provider)
        {
            client = provider.Client;
        }

        #region Public Methods

        public async Task<IUserInfo> GetUserWithLicenses(string userPrincipalName)
        {
            var filter = $"userPrincipalName eq '{EncodeUPN(userPrincipalName)}'";
            var res = await GetGraphUsers(withLicenseFields, filter);
            var user = res.FirstOrDefault();

            return Parse(user);
        }

        public async Task<IUserInfo> GetUserOnly(string userPrincipalName)
        {
            var filter = $"userPrincipalName eq '{EncodeUPN(userPrincipalName)}'";
            var res = await GetGraphUsers(minimalFields, filter);
            var user = res.FirstOrDefault();

            return Parse(user);
        }

        #endregion

        #region Private Methods

        private UserInfo Parse(User user)
        {
            if (user == default(User))
            {
                return null;
            }

            return new UserInfo
            {
                DisplayName = user.DisplayName,
                Mail = user.Mail,
                Id = user.Id,
                UserPrincipalName = user.UserPrincipalName,
                Licenses = user.AssignedLicenses?.Select(c => c.SkuId.Value).ToList() ?? new List<Guid>()
            };
        }

        private async Task<List<User>> GetGraphUsers(string select, string filter)
        {
            var usersPage = await this.client.Users.Request().Select(select).Filter(filter).GetAsync();
            var users = new List<User>();

            while (usersPage.Count > 0)
            {
                users.AddRange(usersPage);

                if (usersPage.NextPageRequest != null)
                {
                    usersPage = await usersPage.NextPageRequest.GetAsync();
                }
                else
                {
                    break;
                }
            }

            return users;
        }

        #endregion
        public string EncodeUPN(string value)
        {
            return System.Web.HttpUtility.UrlEncode((value ?? string.Empty).Replace("'", "''"));
        }
    }
}
