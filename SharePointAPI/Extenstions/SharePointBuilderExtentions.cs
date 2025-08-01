using System;

using Microsoft.Azure.Functions.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

namespace SharePointAPI
{
    /// <summary>
    /// SharePoint services builders extensions
    /// </summary>
    public static class SharePointBuilderExtentions
    {
        /// <summary>
        /// Builds and configures SharePoint API services with Application only permissions in .net Core DI.
        /// </summary>
        /// <param name="builder">Function services builder</param>
        /// <param name="sqlConnectionString">SQL data base connection string</param>
        /// <returns></returns>
        public static IFunctionsHostBuilder AddSharePointAPIMSALAppOnly(this IFunctionsHostBuilder builder, Action<SharePointAppOnlyOptions> configureOptions)
        {
            builder.Services.Configure(configureOptions);
            builder.Services.AddScoped<ISharePointAppOnlyAuthProvider, SharePointAppOnlyAuthProvider>();
            builder.Services.AddTransient<ISPTenantService, SPTenantService>();
            builder.Services.AddTransient<ISPSiteUsersService, SPSiteUsersService>();
            builder.Services.AddTransient<ISPFileUploadingService, SPFileUploadingService>();

            return builder;
        }
    }
}
