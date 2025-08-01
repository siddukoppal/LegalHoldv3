namespace LH.Functions
{
    internal class ComplianceManagementSettings
    {
        public string ComplianceAdminsGroup { get; set; }        
        public string ComplianceSbConnectionString { get; set; }        
        public int ResetAppAfter { get; set; }        
        public int BusResponceTimeoutMins { get; set; }        
        public int BusEdiscoveryRequestsDelayMins { get; set; }        
    }
}
