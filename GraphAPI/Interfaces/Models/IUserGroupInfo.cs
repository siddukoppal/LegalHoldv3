namespace GraphAPI
{
    /// <summary>
    /// Azure AD user group information
    /// </summary>
    public interface IUserGroupInfo
    {
        /// <summary>
        /// Group display name
        /// </summary>
        string DisplayName { get; set; }

        /// <summary>
        /// Group object id
        /// </summary>
        string Id { get; set; }

        /// <summary>
        /// Is particular user a member of group
        /// </summary>
        bool IsMember { get; set; }

        /// <summary>
        /// Is particular user an owner of group
        /// </summary>
        bool IsOwner { get; set; }

        /// <summary>
        /// Is this group associated with MS team
        /// </summary>
        bool IsTeamsGroup { get; set; }

        /// <summary>
        /// Is this securiry group
        /// </summary>
        bool IsSecurityGroup { get; set; }

        /// <summary>
        /// Mailbox of O365 group
        /// </summary>
        string Mail { get; set; }
    }
}