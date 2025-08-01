namespace SharePointAPI
{
    /// <summary>
    /// Provides methods for working with SharePoint site collection users
    /// </summary>
    public interface ISPSiteUsersService
    {
        /// <summary>
        /// Gets SharePoint site users map
        /// </summary>
        /// <param name="siteUrl">SharePoint site absolute url</param>
        /// <returns></returns>
        ISPSiteUsersMap GetSiteUsersMap(string siteUrl);
    }
}