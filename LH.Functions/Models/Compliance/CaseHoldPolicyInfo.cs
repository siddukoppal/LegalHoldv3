using System.Collections.Generic;

namespace LH.Functions.Models
{
    internal class CaseHoldPolicyInfo
    {
        public List<string> ExchangeLocations { get; set; }
        public List<string> SharePointLocations { get; set; }
        public string Mode { get; set; }
        public string DistributionStatus { get; set; }
        public string Name { get; set; }
    }
}
