namespace SharePointAPI
{
    /// <summary>
    /// Set of required options for making access to SharePoint tenant using application only permissions
    /// </summary>
    public class SharePointAppOnlyOptions
    {
        /// <summary>
        /// Gets or sets the Azure AD application identifier.
        /// </summary>
        /// <value>
        /// The application identifier.
        /// </value>
        public string AppId { get; set; }
        /// <summary>
        ///Thumbprint of sertificate for SharePoint Access
        /// </summary>
        /// <value>
        /// The application secret.
        /// </value>
        public string CertificateThumbprint { get; set; }
        /// <summary>
        /// Gets or sets the tenant (directory) identifier.
        /// </summary>
        /// <value>
        /// The tenant identifier.
        /// </value>
        public string TenantId { get; set; }

        /// <summary>
        /// Gets or sets the tenant admin absolute URL.
        /// </summary>
        /// <value>
        /// The tenant identifier.
        /// </value>
        public string TenantAdminUrl { get; set; }
    }
}
