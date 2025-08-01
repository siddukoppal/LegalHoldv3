namespace GraphAPI
{
    /// <summary>
    ///  Set of required options for making access to Graph API using application only permissions
    /// </summary>
    public class GraphAppOnlyOptions
    {
        /// <summary>
        /// Azure AD application identifier.
        /// </summary>
        public string AppId { get; set; }

        /// <summary>
        ///Thumbprint of sertificate for SharePoint Access
        /// </summary>
        public string CertificateThumbprint { get; set; }

        /// <summary>
        /// The tenant (directory) identifier.
        /// </summary>
        public string TenantId { get; set; }
    }
}

