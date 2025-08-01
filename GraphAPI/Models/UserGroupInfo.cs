namespace GraphAPI.Models
{
    /// <inheritdoc cref="IUserGroupInfo" />
    internal class UserGroupInfo : IUserGroupInfo
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }
        public bool IsTeamsGroup { get; set; }
        public bool IsMember { get; set; }
        public bool IsOwner { get; set; }
        public bool IsSecurityGroup { get; set; }
        public string Mail { get; set; }
    }
}
