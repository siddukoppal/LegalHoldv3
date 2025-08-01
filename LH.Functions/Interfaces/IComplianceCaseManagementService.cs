using GraphAPI;
using LH.Functions.Models;

using System.Collections.Generic;
using System.Threading.Tasks;

namespace LH.Functions
{
    /// <summary>
    /// Provides methods for requests recognition in email
    /// </summary>
    internal interface IComplianceCaseManagementService
    {
        public Task ActivateComplianceCase(IUserInfo user, List<string> newMembers = null);
        public Task<ComplianceProcessingResult> ActivateComplianceCaseWithNewResources(IUserInfo user, UserResourcesAccessMap accessMap, List<string> newMembers = null, string newRule = null);
        public Task<ComplianceProcessingResult> UpdateUserComplianceCase(IUserInfo user, UserResourcesAccessMap accessMap, List<string> newMembers = null, string newRule = null, bool skipAddingLocations = false);
        public Task<ComplianceProcessingResult> CloseUserComplianceCase(string userPrincipalName);
        public Task<ComplianceProcessingResult> ActivateLitigationHold(IUserInfo user);
        public Task<ComplianceProcessingResult> RemoveLitigationHold(string user, bool isFromUpdate);
        public Task SendResetRequestThroughBus();
    }
}