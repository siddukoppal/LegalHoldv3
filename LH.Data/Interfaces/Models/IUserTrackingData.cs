using System;
using System.Collections.Generic;

namespace LH.Data
{
    public interface IUserTrackingData : IUserTrackingBasicData
    {
        public bool? UserExists { get; set; }
        public bool? HasLicense { get; set; }
        public string? LicenseType { get; set; }
        public DateTime? LitigationHoldEnableDateTime { get; set; }
        public DateTime? LitigationHoldDisableDateTime { get; set; }
        public DateTime? ComplianceCaseFirstApplyTime { get; set; }
        public DateTime? LastComplianceCaseUpdateDateTime { get; }
        public DateTime? ComplianceCaseClosedDateTime { get; }
        public DateTime? CaseFailedDateTime { get; }
        public IUserComplianceResources ComplianceResources { get; set; }
        public List<string> CaseMembers { get; set; }
        public string? CaseRule { get; set; }
        public DateTime? UserTrackingRangeStartDate { get; set; }
        public DateTime? UserTrackingRangeEndDate { get; set; }

    }
}




