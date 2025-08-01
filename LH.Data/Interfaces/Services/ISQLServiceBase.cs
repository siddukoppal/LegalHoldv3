namespace LH.Data
{
    /// <summary>
    /// Provides base functionality for SQL data service
    /// </summary>
    public interface ISQLServiceBase
    {
        /// <summary>
        /// Saves all changes to database since previous save
        /// </summary>
        void SaveAllData();
    }
}