using System.Collections.Generic;

namespace LH.Data
{
    public interface IUserComplianceResources
    {
        List<string> Mailboxes { get; set; }
        List<string> SitesUrls { get; set; }

    }
}