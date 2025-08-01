using System;
using System.Collections.Generic;

namespace GraphAPI.Models
{
    /// <inheritdoc cref="IUserInfo"/>
    internal class UserInfo : IUserInfo
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }
        public string Mail { get; set; }
        public string UserPrincipalName { get; set; }
        public List<Guid> Licenses { get; set; }
    }
}
