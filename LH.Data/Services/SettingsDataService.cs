using System;
using System.Linq;

using LH.Data.Models;

namespace LH.Data
{
    /// <inheritdoc cref="ISettingsDataService"/>
    public class SettingsDataService : SQLServiceBase, ISettingsDataService
    {
        private const string serviceNowLastSynchronization= "ServiceNowLastSynchronization";
        public SettingsDataService(LHContext context) : base(context) { }

        public DateTime? GetServiceNowLastSyncTime()
        {
            var setting= this.context.Settings.Where(c => c.Key == serviceNowLastSynchronization).FirstOrDefault();
            if (setting == null)
            {
                return null;
            }

            if(DateTime.TryParse(setting.Value,out var result))
            {
                return result;
            }

            return null;
        }

        public void SetServiceNowLastSyncTime(DateTime date, bool saveChanges = true)
        {
            var setting = this.context.Settings.Where(c => c.Key == serviceNowLastSynchronization).FirstOrDefault();

            if (setting != null)
            {
                setting.Value = date.ToString();
                this.context.Settings.Update(setting);
            }
            else
            {
                this.context.Settings.Add(new SettingEntity { Key=serviceNowLastSynchronization,Value=date.ToString() });
            }

            if (saveChanges)
            {
                this.SaveAllData();
            }
        }

    }
}
