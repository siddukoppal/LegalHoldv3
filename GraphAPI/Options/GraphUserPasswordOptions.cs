using System.Security;

namespace GraphAPI
{
    /// <summary>
    ///  Set of required options for making access to Graph API using delegated permissions and user credentials
    /// </summary>
    public class GraphUserPasswordOptions
    {
        /// <summary>
        /// The Azure AD application identifier.
        /// </summary>
        public string AppId { get; set; }     

        /// <summary>
        /// The tenant (directory) identifier.
        /// </summary>
        public string TenantId { get; set; }

        /// <summary>
        /// Service user scopes
        /// </summary>
        public string[] Scopes { get; set; }      
        
        /// <summary>
        /// Service user login name
        /// </summary>
        public string LoginName { get; set; }

        /// <summary>
        /// Password string
        /// </summary>
        public SecureString Password { get; set; }        

          
        
    }
}

