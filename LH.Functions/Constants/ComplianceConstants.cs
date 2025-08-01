namespace LH.Functions
{
    internal static class ComplianceConstants
    {
        public const int ComplianceCaseNameLengthLimit = 64;
        public const int ComplianceSpLocationsLimit = 100;
        public const int ComplianceExchangeLocationsLimit = 1000;
        public const string ComplianceCaseHoldCreateOperation = "CREATE";
        public const string ComplianceCaseHoldUpdateOperation = "UPDATE";
        public const string ComplianceCaseHoldRemoveOperation = "REMOVE";
        public const string ComplianceRuleNoDate = "CreatedBy:\"{{UserName}}\" OR SenderAuthor:\"{{UserName}}\"";
        public const string ComplianceRuleStartDate = "(CreatedBy:\"{{UserName}}\" OR SenderAuthor:\"{{UserName}}\") AND Date>\"{{StartDate}}\"";
        public const string ComplianceRuleEndDate = "(CreatedBy:\"{{UserName}}\" OR SenderAuthor:\"{{UserName}}\") AND Date<\"{{EndDate}}\"";
        public const string ComplianceRuleBothDates = "(CreatedBy:\"{{UserName}}\" OR SenderAuthor:\"{{UserName}}\") AND Date>\"{{StartDate}}\" AND Date<\"{{EndDate}}\"";
    }
}