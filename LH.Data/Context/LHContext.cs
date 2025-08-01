using System;

using Microsoft.EntityFrameworkCore;
using LH.Data.Models;

#nullable disable

namespace LH.Data
{
    public class LHContext : DbContext
    {
        public LHContext() { }
        public LHContext(DbContextOptions<LHContext> options) : base(options) { }

        internal DbSet<UserTrackingEntity> UserTrackings { get; set; }
        internal DbSet<SettingEntity> Settings { get; set; }
        internal DbSet<TrackedSiteEntity> TrackedSites { get; set; }
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                throw new Exception("SQL server is not configured!");
            }
        }
    }
}
