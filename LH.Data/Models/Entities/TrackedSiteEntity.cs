using System.ComponentModel.DataAnnotations.Schema;

namespace LH.Data.Models
{
    [Table("TrackedSites")]
    internal partial class TrackedSiteEntity
    {
        public int Id { get; set; }
        public string SiteUrl { get; set; }
    }
}
