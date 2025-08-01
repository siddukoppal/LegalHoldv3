using System;
using System.Collections.Generic;

namespace LH.Data
{
    /// <summary>
    /// Provides methods for working with data of track requests
    /// </summary>
    public interface IUserTrackingsDataService : ISQLServiceBase
    {
        public IUserComplianceResources CreateComplianceResources(List<string> spSiteUrls, List<string> mailboxes);
        public void CreateNewTracking(string userPrincipalName, DateTime? startDate, DateTime? endDate, bool saveChanges = true);
        List<IUserTrackingBasicData> GetAllUserTrackingsBaseData();
        List<IUserTrackingBasicData> GetAllUserTrackingsBaseDataForActivation();
        List<IUserTrackingBasicData> GetAllActiveUserTrackingsBaseData();
        //List<IUserTrackingBasicData> GetAllUserTrackingsBaseDataForClosing();
        IUserTrackingData GetUserTracking(int id);
        public void SetUserTrackingDates(int id, DateTime? startDate, DateTime? endDate, bool saveChanges = true);
        public void SetUserTrackingRestartStatus(int id, bool saveChanges = true);
        public void SetUserTrackingClosingStatus(int id, bool saveChanges = true);
        public void SetValidationResults(int id, bool hasLicense, string licenceType, bool userExists, bool saveChanges = true);
        void SetUserTrackingClosingRefreshStatus(int id, bool saveChanges = true);
        void SetUserTrackingClosedStatus(int id, bool saveChanges = true);
        void SetUserTrackingUpdatedData(int id, IUserComplianceResources accessMap, string newRule = null, List<string> newMembers = null, bool saveChanges = true);
        void SetUserTrackingFailedStatus(int id, bool saveChanges = true);
        void SetUserTrackingActiveWithConflictStatus(int id, bool saveChanges = true);
        void SetUserTrackingLitigationActiveStatus(int id, bool saveChanges = true);
        void SetUserTrackingLitigationRemoved(int id, bool saveChanges = true);
        void SetUserTrackingLitigationToE5ActiveWithConflictStatus(int id, bool saveChanges = true);
        List<IUserTrackingData> GetDataByDate(DateTime startDate, DateTime endDate);
        List<IUserTrackingData> GetDataByUPN(string UPN);
    }
}