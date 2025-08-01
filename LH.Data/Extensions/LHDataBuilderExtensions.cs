using LH.Data.Models.DTO;

using Microsoft.Azure.Functions.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using System;

namespace LH.Data
{
    /// <summary>
    /// LH Data services builders extensions
    /// </summary>
    public static class LHDataBuilderExtensions
    {
        /// <summary>
        /// Builds and configures LH data services in .net Core DI.
        /// </summary>
        /// <param name="builder">Function services builder</param>
        /// <param name="sqlConnectionString">SQL data base connection string</param>
        /// <returns></returns>
        public static IFunctionsHostBuilder AddLHSql(this IFunctionsHostBuilder builder, string sqlConnectionString)
        {

            builder.Services.AddDbContext<LHContext>(options =>
                options.UseSqlServer(sqlConnectionString,
                    sqlServerOptionsAction: sqlOptions => sqlOptions.EnableRetryOnFailure(maxRetryCount: 10, maxRetryDelay: TimeSpan.FromSeconds(3), errorNumbersToAdd: null)
                ),
                ServiceLifetime.Transient);
            builder.Services.AddTransient<IUserTrackingsDataService, UserTrackingsDataService>();
            builder.Services.AddTransient<ISettingsDataService, SettingsDataService>();
            builder.Services.AddTransient<ITrackedSitesDataService, TrackedSitesDataService>();
            builder.Services.AddSingleton<ITrackingStatuses, TrackingStatuses>();
            builder.Services.AddSingleton<ILicenseTypes, LicenseTypes>();
            builder.Services.AddTransient<IUserTrackingDataParser, UserTrackingDataParser>();
            return builder;
        }

    }
}
