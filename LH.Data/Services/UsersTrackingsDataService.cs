using System;
using System.Collections.Generic;
using System.Linq;

using LH.Data.Models;
using LH.Data.Models.DTO;

namespace LH.Data
{
    /// <inheritdoc cref="IUserTrackingsDataService"/>
    public class UserTrackingsDataService : SQLServiceBase, IUserTrackingsDataService
    {
        private readonly ITrackingStatuses statuses;
        public UserTrackingsDataService(LHContext context, ITrackingStatuses trackingStatuses) : base(context)
        {
            this.statuses = trackingStatuses;
        }

        public IUserComplianceResources CreateComplianceResources(List<string> spSiteUrls, List<string> mailboxes)
        {
            return new UserComplianceResources { SitesUrls = spSiteUrls, Mailboxes = mailboxes };
        }

        public void CreateNewTracking(string userPrincipalName, DateTime? startDate, DateTime? endDate, bool saveChanges = true)
        {
            this.context.UserTrackings.Add(new UserTrackingEntity { Status = statuses.New, UserPrincipalName = userPrincipalName, UserTrackingRangeStartDate = startDate, UserTrackingRangeEndDate = endDate });

            if (saveChanges)
            {
                this.SaveAllData();
            }
        }

        public List<IUserTrackingBasicData> GetAllUserTrackingsBaseData()
        {
            var entities = this.context.UserTrackings.Select(e => new { e.Id, e.Status, e.UserPrincipalName });
            return entities.Select(c => new UserTrackingData { Id = c.Id, UserPrincipalName = c.UserPrincipalName, Status = c.Status })
                .Cast<IUserTrackingBasicData>().ToList();
        }

        public List<IUserTrackingBasicData> GetAllUserTrackingsBaseDataForActivation()
        {
            var entities = this.context.UserTrackings.Where(c => c.Status == this.statuses.New || c.Status == this.statuses.Restart || c.Status == this.statuses.Litigation || c.Status == this.statuses.LitigationWithConflicts)
                .Select(e => new { e.Id, e.Status, e.UserPrincipalName });
            return entities.Select(c => new UserTrackingData { Id = c.Id, UserPrincipalName = c.UserPrincipalName, Status = c.Status })
                .Cast<IUserTrackingBasicData>().ToList();
        }


        public IUserTrackingData GetUserTracking(int id)
        {
            var res = this.context.UserTrackings.Where(c => c.Id == id).FirstOrDefault();
            if (res != null)
            {
                return FromSqlEntity(res);
            }

            return null;
        }

        public List<IUserTrackingBasicData> GetAllActiveUserTrackingsBaseData()
        {
            var entities = this.context.UserTrackings.Where(c =>
            c.Status == this.statuses.Active || c.Status == this.statuses.ActiveWithConflicts ||
            c.Status == this.statuses.Closing || c.Status == this.statuses.ClosingRefresh)
                .Select(e => new { e.Id, e.Status, e.UserPrincipalName });
            return entities.Select(c => new UserTrackingData { Id = c.Id, UserPrincipalName = c.UserPrincipalName, Status = c.Status })
                .Cast<IUserTrackingBasicData>().ToList();
        }

        // Not userd, merged with GetAllActiveUserTrackingsBaseData
        //public List<IUserTrackingBasicData> GetAllUserTrackingsBaseDataForClosing()
        //{
        //    var entities = this.context.UserTrackings.Where(c => c.Status == this.statuses.Closing)
        //        .Select(e => new { e.Id, e.Status, e.UserPrincipalName });
        //    return entities.Select(c => new UserTrackingData { Id = c.Id, UserPrincipalName = c.UserPrincipalName, Status = c.Status })
        //        .Cast<IUserTrackingBasicData>().ToList();
        //}

        public void SetUserTrackingDates(int id, DateTime? startDate, DateTime? endDate, bool saveChanges = true)
        {
            UpdateUserTrackingById(id, item =>
            {
                item.UserTrackingRangeStartDate = startDate;
                item.UserTrackingRangeEndDate = endDate;
                item.LastUpdateDateTime = DateTime.UtcNow;
            }, saveChanges);
        }

        public void SetUserTrackingRestartStatus(int id, bool saveChanges = true)
        {
            UpdateUserTrackingById(id, item =>
            {
                item.Status = this.statuses.Restart;
                item.LastUpdateDateTime = DateTime.UtcNow;
            }, saveChanges);
        }

        public void SetUserTrackingClosingStatus(int id, bool saveChanges = true)
        {
            UpdateUserTrackingById(id, item =>
            {
                item.Status = this.statuses.Closing;
                item.LastUpdateDateTime = DateTime.UtcNow;
            }, saveChanges);
        }

        public void SetUserTrackingClosingRefreshStatus(int id, bool saveChanges = true)
        {
            UpdateUserTrackingById(id, item =>
            {
                item.Status = this.statuses.ClosingRefresh;
                item.LastUpdateDateTime = DateTime.UtcNow;
            }, saveChanges);
        }

        public void SetUserTrackingClosedStatus(int id, bool saveChanges = true)
        {
            UpdateUserTrackingById(id, item =>
            {
                item.Status = this.statuses.Closed;
                item.ComplianceCaseClosedDateTime = DateTime.UtcNow;
                item.LastUpdateDateTime = DateTime.UtcNow;
                item.ComplianceCaseFirstApplyTime = null;
            }, saveChanges);
        }

        public void SetUserTrackingUpdatedData(int id, IUserComplianceResources complianceResources, string newRule = null, List<string> newMembers = null, bool saveChanges = true)
        {
            var item = this.context.UserTrackings.Where(c => c.Id == id).Select(c => c).FirstOrDefault();
            var firstApply = item.ComplianceCaseFirstApplyTime == null ? DateTime.UtcNow : item.ComplianceCaseFirstApplyTime;

            UpdateUserTrackingById(id, e =>
            {
                e.ComplianceResources = new UserComplianceResources(complianceResources).ToJson();
                if (newRule != null)
                {
                    e.CaseRule = newRule;
                }
                if (newMembers != null)
                {
                    e.CaseMembers = string.Join(';', newMembers);
                }
                e.Status = this.statuses.Active;
                e.LastUpdateDateTime = DateTime.UtcNow;
                e.LastComplianceCaseUpdateDateTime = DateTime.UtcNow;
                e.LastFailDateTime = null;
                e.ComplianceCaseFirstApplyTime = firstApply;
            }, saveChanges);
        }

        public void SetUserTrackingLitigationActiveStatus(int id, bool saveChanges = true)
        {
            UpdateUserTrackingById(id, e =>
            {
                e.Status = this.statuses.Litigation;
                e.LastUpdateDateTime = DateTime.UtcNow;
                e.LitigationHoldEnableDateTime = DateTime.UtcNow;
                e.LastFailDateTime = null;
            }, saveChanges);
        }

        public void SetUserTrackingLitigationRemoved(int id, bool saveChanges = true)
        {
            UpdateUserTrackingById(id, e =>
            {
                e.LitigationHoldDisableDateTime = DateTime.UtcNow;
            }, saveChanges);
        }

        public void SetUserTrackingLitigationToE5ActiveWithConflictStatus(int id, bool saveChanges = true)
        {
            UpdateUserTrackingById(id, e =>
            {
                e.Status = this.statuses.LitigationWithConflicts;
                e.LastUpdateDateTime = DateTime.UtcNow;
                e.LastComplianceCaseUpdateDateTime = DateTime.UtcNow;
                e.LastFailDateTime = null;
            }, saveChanges);
        }

        public void SetUserTrackingActiveWithConflictStatus(int id, bool saveChanges = true)
        {
            UpdateUserTrackingById(id, e =>
            {
                e.Status = this.statuses.ActiveWithConflicts;
                e.LastUpdateDateTime = DateTime.UtcNow;
                e.LastComplianceCaseUpdateDateTime = DateTime.UtcNow;
                e.LastFailDateTime = null;
            }, saveChanges);
        }

        public void SetUserTrackingFailedStatus(int id, bool saveChanges = true)
        {
            UpdateUserTrackingById(id, e =>
            {
                e.LastUpdateDateTime = DateTime.UtcNow;
                e.LastFailDateTime = DateTime.UtcNow;
            }, saveChanges);
        }

        public void SetValidationResults(int id, bool hasLicense, string licenceType, bool userExists, bool saveChanges = true)
        {
            UpdateUserTrackingById(id, e => { e.HasLicense = hasLicense; e.LicenseType = licenceType; e.UserExists = userExists; }, saveChanges);
        }

        public List<IUserTrackingData> GetDataByDate(DateTime startDate, DateTime endDate)
        {
            var data = this.context.UserTrackings.Where(e => e.LitigationHoldEnableDateTime.Value.Date >= startDate.Date && e.LitigationHoldEnableDateTime.Value.Date <= endDate.Date
                || e.ComplianceCaseFirstApplyTime.Value.Date >= startDate.Date && e.ComplianceCaseFirstApplyTime.Value.Date <= endDate);

            return data.Select(e => FromSqlEntity(e)).ToList();
        }

        public List<IUserTrackingData> GetDataByUPN(string UPN)
        {
            var data = this.context.UserTrackings.FirstOrDefault(e => e.UserPrincipalName == UPN);
            return new List<IUserTrackingData> { FromSqlEntity(data) };
        }

        private void UpdateUserTrackingById(int id, Action<UserTrackingEntity> action, bool saveChanges = true)
        {
            var item = this.context.UserTrackings.Where(c => c.Id == id).Select(c => c).FirstOrDefault();

            action(item); 

            this.context.Update(item);

            if (saveChanges)
            {
                this.SaveAllData();
            }
        }

        private static IUserTrackingData FromSqlEntity(UserTrackingEntity model)
        {
            var members = string.IsNullOrEmpty(model.CaseMembers) ? new List<string>() : model.CaseMembers.Split(";").ToList();

            return new UserTrackingData
            {
                Id = model.Id,
                UserPrincipalName = model.UserPrincipalName,
                Status = model.Status,
                LitigationHoldEnableDateTime = model.LitigationHoldEnableDateTime,
                LitigationHoldDisableDateTime = model.LitigationHoldDisableDateTime,
                ComplianceCaseFirstApplyTime = model.ComplianceCaseFirstApplyTime,
                LastComplianceCaseUpdateDateTime = model.LastComplianceCaseUpdateDateTime,
                ComplianceCaseClosedDateTime = model.ComplianceCaseClosedDateTime,
                CaseFailedDateTime = model.LastFailDateTime,
                UserExists = model.UserExists,
                HasLicense = model.HasLicense,
                LicenseType = model.LicenseType,
                ComplianceResources = UserComplianceResources.FromJson(model.ComplianceResources),
                CaseMembers = members,
                CaseRule = model.CaseRule,
                UserTrackingRangeStartDate = model.UserTrackingRangeStartDate,
                UserTrackingRangeEndDate = model.UserTrackingRangeEndDate
            };
        }
    }
}
