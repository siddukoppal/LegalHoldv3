
using CsvHelper.Configuration.Attributes;

namespace LH.Functions.Models
{
    class TrackedUserCSVRecord
    {
        [Name("u_employee.email")]
        public string UserPrincipaName { get; set; }
        [Name("u_start_date")]
        public string CaseStartDate { get; set; }
        [Name("u_end_date")]
        public string CaseEndDate { get; set; }
    }
}
