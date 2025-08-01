using GraphAPI;
using LH.Data;

namespace LH.Functions.Models
{
    /// <summary>
    /// Provides track request with validated tracked person
    /// </summary>
    internal class ValidUserTracking
    {
        /// <summary>
        /// Data provided by database
        /// </summary>
        public IUserTrackingBasicData Data { get; set; }
        /// <summary>
        /// Tracked details from AAD
        /// </summary>
        public IUserInfo User { get; set; }
        /// <summary>
        /// Licence type
        /// </summary>
        public string LicenseType { get; set; }

        /// <summary>
        /// Currently assigned Licenses - comma-separated
        /// </summary>
        public string CurrentLicense { get; set; }
    }
}
