using System.ComponentModel.DataAnnotations.Schema;

#nullable disable

namespace LH.Data.Models
{
    [Table("Settings")]
    internal class SettingEntity
    {
        public int Id { get; set; }
        public string Key { get; set; }
        public string Value { get; set; }
    }
}
