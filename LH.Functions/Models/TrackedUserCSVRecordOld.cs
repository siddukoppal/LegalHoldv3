
using CsvHelper.Configuration.Attributes;

namespace LH.Functions.Models
{
    class TrackedUserCSVRecordOld
    {
        [Name("u_employee.user_name")]
        public string UserPrincipaName { get; set; }
    }
}
