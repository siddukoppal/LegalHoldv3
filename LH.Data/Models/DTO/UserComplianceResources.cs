using Newtonsoft.Json;

using System.Collections.Generic;

namespace LH.Data.Models.DTO
{
    internal class UserComplianceResources : IUserComplianceResources
    {
        public List<string> Mailboxes { get; set; }
        public List<string> SitesUrls { get; set; }

        public UserComplianceResources() { }

        public UserComplianceResources(IUserComplianceResources resources) {
            Mailboxes = resources.Mailboxes;
            SitesUrls = resources.SitesUrls;
        }

        public static UserComplianceResources FromJson(string jsonData)
        {
            if (string.IsNullOrEmpty(jsonData))
            {
                return null;
            }

            return JsonConvert.DeserializeObject<UserComplianceResources>(jsonData);
        }

        public string ToJson()
        {
            return JsonConvert.SerializeObject(this);
        }
    }
}
