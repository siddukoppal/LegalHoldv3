namespace SharePointAPI
{
    /// <summary>
    /// SharePoint site collection user identity
    /// </summary>
    public interface ISPUserIdentity
    {
        /// <summary>
        /// SharePoint login name
        /// </summary>
        string LoginName { get; set; }

        /// <summary>
        /// Is security or O365 group
        /// </summary>
        bool IsGroup { get; set; }
    }
}