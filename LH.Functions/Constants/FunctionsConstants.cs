namespace LH.Functions
{
    internal static class FunctionsConstants
    {
        public static class FuncNames
        {
            public const string LegalHoldProcessingRun = "LegalHoldProcessingRun";
            public const string LegalHoldProcessingHttpRun = "LegalHoldProcessingHttpRun";
            public const string LegalHoldProcessingRunOrchestrator = "LegalHoldProcessingRunOrchestrator";

            public const string UsersSynchronizationActivity = "UsersSynchronizationActivity";
            public const string UsersValidationActivity = "UsersValidationActivity";
            public const string SharePointAccessExtractionActivity = "SharePointAccessExtractionActivity";            

            public const string UserTrackingsUpdateFlowRunOrhestrator = "UserTrackingsUpdateFlowRunOrhestrator";
            public const string UserTrackingsUpdateFlowRun = "UserTrackingsUpdateFlowRun";
            public const string UserTrackingsUpdateFlowHttpRun = "UserTrackingsUpdateFlowHttpRun";
            public const string UserTrackingsUpdateActivity = "UserTrackingsUpdateActivity";

            public const string UserTrackingsActivationFlowRunOrhestrator = "UserTrackingsActivationFlowRunOrhestrator";
            public const string UserTrackingsActivationFlowRun = "UserTrackingsActivationFlowRun";
            public const string UserTrackingsActivationFlowHttpRun = "UserTrackingsActivationFlowHttpRun";
            public const string UserTrackingsActivationActivity = "UserTrackingsActivationActivity";
        }

        public static class Instances
        {
            public const string GlobalPostfix = "LhProd";
            public const string MainOrchestrationInstancePrefix = "MainOrchestrationInstance" + GlobalPostfix;
            public const string UserTrackingsActivationOrchestrationInstancePrefix = "UserTrackingsActivationOrchestrationInstance" + GlobalPostfix;
            public const string UserTrackingsUpdateOrchestrationInstancePrefix = "UserTrackingsUpdateOrchestrationInstance" + GlobalPostfix;
            public static readonly string GlobalInstance = "Global" + GlobalPostfix + System.Guid.NewGuid().ToString();
        }
    }
}
