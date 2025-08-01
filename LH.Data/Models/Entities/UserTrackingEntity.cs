using System;
using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace LH.Data.Models
{
    [Table("UserTrackings")]
    internal partial class UserTrackingEntity
    {
        public int Id { get; set; }
        public string UserPrincipalName { get; set; }
        public bool? UserExists { get; set; }
        public bool? HasLicense { get; set; }  
        public string? LicenseType { get; set; }
        public DateTime? UserTrackingRangeStartDate { get; set; }
        public DateTime? UserTrackingRangeEndDate { get; set; }
        public DateTime? LitigationHoldEnableDateTime { get; set; }
        public DateTime? LitigationHoldDisableDateTime { get; set; }
        public DateTime? ComplianceCaseFirstApplyTime { get; set; }
        public DateTime? LastComplianceCaseUpdateDateTime { get; set; }
        public DateTime? ComplianceCaseClosedDateTime { get; set; }
        public string Status { get; set; }
        public DateTime? LastUpdateDateTime { get; set; }
        public string?  ComplianceResources { get; set; }
        public string? CaseMembers { get; set; }
        public string? CaseRule { get; set; }
        public DateTime? LastFailDateTime { get; set; }
    }
}
