using System.Collections.Generic;
using System.Threading.Tasks;

namespace LH.Functions.Services
{
    /// <summary>
    /// Processes users requests for tracking system from email attachment and returns list of users not found in AAD
    /// </summary>
    internal interface IUsersSynchronizationService
    {
        /// <summary>
        /// Processes incoming user request to SQL data base
        /// </summary>
        Task SyncUsersForTracking();
    }
}