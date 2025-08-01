using LH.Data;

namespace LH.Functions.Models
{
    /// <summary>
    /// Provides track request data with reason of failedValidation
    /// </summary>
    internal class InvalidUserTracking : FailedValidationParams
    {
        /// <summary>
        /// Data provided by database
        /// </summary>
        public IUserTrackingBasicData Data { get; set; }
    }
}
