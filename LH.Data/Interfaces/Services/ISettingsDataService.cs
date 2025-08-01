using System;

namespace LH.Data
{
    /// <summary>
    /// Provides methods for working with solution settings stored in database
    /// </summary>
    public interface ISettingsDataService: ISQLServiceBase
    {
        /// <summary>
        /// Gets last service now synchronization DateTime from database
        /// </summary>
        /// <returns></returns>
        DateTime? GetServiceNowLastSyncTime();
        /// <summary>
        /// Stores new last service now synchronization DateTime in database
        /// </summary>
        /// <param name="DateTime">last service now synchronization DateTime</param>
        /// <param name="saveChanges">If true, stores changes in database through method, otherwise - not</param>
        void SetServiceNowLastSyncTime(DateTime DateTime, bool saveChanges = true);
    }
}