using System;
using System.Collections.Generic;

namespace LH.Data.Models.DTO
{
    /// <inheritdoc cref="IUserTrackingData"/>
    public class UserTrackingData : IUserTrackingData
    {
        public int Id { get; set; }
        public string UserPrincipalName { get; set; }
        public bool? UserExists { get; set; }
        public bool? HasLicense { get; set; }
        public string? LicenseType { get; set; }
        public DateTime? LitigationHoldEnableDateTime { get; set; }
        public DateTime? LitigationHoldDisableDateTime { get; set; }
        public DateTime? ComplianceCaseFirstApplyTime { get; set; }
        public DateTime? LastComplianceCaseUpdateDateTime { get; set; }
        public DateTime? ComplianceCaseClosedDateTime { get; set; }
        public string Status { get; set; }
        public DateTime? CaseFailedDateTime { get; set; }
        public IUserComplianceResources? ComplianceResources { get; set; }
        public List<string> CaseMembers { get; set; }
        public string? CaseRule { get; set; }
        public DateTime? UserTrackingRangeStartDate { get; set; }
        public DateTime? UserTrackingRangeEndDate { get; set; }
    }
}