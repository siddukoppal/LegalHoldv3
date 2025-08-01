namespace SharePointAPI.Models
{
    /// <inheritdoc cref="ISPUserIdentity"/>
    class SPUserIdentity : ISPUserIdentity
    {
        public string LoginName { get; set; }     
        public bool IsGroup { get; set; }
    }
}
