using System;
using System.Collections.Generic;
using System.Text;

namespace LH.Functions.Models
{
    internal class CaseHoldPolicyOperationDetails
    {
        public string PolicyName { get; set; }
        public string CaseName { get; set; }        
        public string UserName { get; set; }
        public string UserPrincipalName { get; set; }
        public string Operation { get; set; }
        public string NewRule { get; set; }

        public List<string> AddExchangeLocations { get; set; }
        public List<string> AddSharePointLocations { get; set; }
        public string Id { get; set; }
       // public List<string> RemoveExchangeLocations { get; set; }
       // public List<string> RemoveSharePointLocations { get; set; }
    }
}
