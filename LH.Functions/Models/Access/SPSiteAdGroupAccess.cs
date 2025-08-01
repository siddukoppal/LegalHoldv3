namespace LH.Functions.Models
{
    /// <summary>
    /// Azure AD group details in SharePoint 
    /// </summary>
    internal class SPSiteAdGroupAccess
    {
        /// <summary>
        /// Group id
        /// </summary>
        public string Id { get; set; }
        /// <summary>
        /// Is security AD group
        /// </summary>
        public bool isSecurityGroup { get; set; }
        /// <summary>
        /// Is group members used for access
        /// </summary>
        public bool isGroupMembers { get; set; }
    }
}
