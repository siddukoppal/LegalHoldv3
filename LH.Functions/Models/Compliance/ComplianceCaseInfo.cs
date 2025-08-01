using System.Collections.Generic;

namespace LH.Functions.Models
{
    internal class ComplianceCaseInfo
    {
        public string Status { get; set; }
        public string CaseName { get; set; }
        public List<CaseHoldPolicyInfo> CasePolicies { get; set; }
    }
}
