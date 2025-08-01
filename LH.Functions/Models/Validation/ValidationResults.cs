using System.Collections.Generic;

using LH.Data;

namespace LH.Functions.Models
{
    /// <summary>
    /// Provides requests splitted by categories after initial validation
    /// </summary>
    internal class ValidationResults
    {
        /// <summary>
        /// New track requests 
        /// </summary>
        public List<ValidUserTracking> ValidUserTrackings { get; set; }
        /// <summary>
        /// Invalid tracks requests (validation failed)
        /// </summary>
        public List<InvalidUserTracking> InvalidUserTrackings { get; set; }

        /// <summary>
        /// Creates new empty ValidationRequests object
        /// </summary>
        /// <returns></returns>
        public static ValidationResults New()
        {
            return new ValidationResults
            {
                ValidUserTrackings = new List<ValidUserTracking>(),
                InvalidUserTrackings = new List<InvalidUserTracking>(),
            };
        }
    }
}
