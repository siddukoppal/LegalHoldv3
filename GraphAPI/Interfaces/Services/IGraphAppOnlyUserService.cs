using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GraphAPI
{
    /// <summary>
    /// Provides methods for working this AD users through Graph API
    /// </summary>
    public interface IGraphAppOnlyUserService
    {
        /// <summary>
        /// Gets AD user info by principalName
        /// </summary>
        /// <param name="userPrincipalName"></param>
        /// <returns></returns>
        Task<IUserInfo> GetUserWithLicenses(string userPrincipalName);

        /// <summary>
        /// Light-weight menthod to get minimal user information
        /// </summary>
        /// <param name="userPrincipalName"></param>
        /// <returns></returns>
        Task<IUserInfo> GetUserOnly(string userPrincipalName);
    }
}