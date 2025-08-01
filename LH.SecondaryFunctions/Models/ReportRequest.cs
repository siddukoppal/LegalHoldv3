using System;

namespace LH.SecondaryFunctions
{
    internal class ReportRequest
    {
        private const string spUserMembership = "i:0#.f|membership|";

        public string Title { get; set; }

        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }

        public string UPN { get; set; }

        public string SPUserLoginName { get; set; }

        public string UserLoginName
        {
            get
            {
                return SPUserLoginName.Replace(spUserMembership, string.Empty);
            }
        }

        public string CurrentUserId { get; set; }

        public string UserDisplayName { get; set; }
    }
}
