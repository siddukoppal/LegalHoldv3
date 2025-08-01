using System;
using System.Collections.Generic;

namespace GraphAPI
{
    /// <summary>
    /// Azure AD user information
    /// </summary>
    public interface IUserInfo
    {
        /// <summary>
        /// AAD user identifier
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// AAD User display name
        /// </summary>
        public string DisplayName { get; set; }

        /// <summary>
        /// AAD User mail
        /// </summary>
        public string Mail { get; set; }

        /// <summary>
        /// AAD user principal name
        /// </summary>
        public string UserPrincipalName { get; set; }

        /// <summary>
        /// List of licenses SKUIds
        /// </summary>
        public List<Guid> Licenses { get; set; }
    }
}
