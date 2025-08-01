using System;

using Microsoft.Azure.Functions.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

namespace GraphAPI
{
    /// <summary>
    /// Graph API services builders extensions
    /// </summary>
    public static class GraphAPIBuilderExtentions
    {
        /// <summary>
        /// Builds and configures Graph API services with Application only permissions in .net Core DI.
        /// </summary>
        /// <param name="builder">Function services builder</param>
        /// <param name="sqlConnectionString">SQL data base connection string</param>
        /// <returns></returns>
        public static IFunctionsHostBuilder AddGraphAPIAppOnly(this IFunctionsHostBuilder builder, Action<GraphAppOnlyOptions> configureOptions)
        {
            builder.Services.Configure(configureOptions);

            builder.Services.AddSingleton<IGraphAppOnlyAuthProvider, GraphAppOnlyAuthProvider>();
            builder.Services.AddSingleton<IGraphAppOnlyClientProvider>(c => new GraphClientProvider(c.GetService<IGraphAppOnlyAuthProvider>()));
            builder.Services.AddTransient<IGraphEmailService, GraphEmailService>();
            builder.Services.AddTransient<IGraphAppOnlyUserService, GraphUserService>();
            builder.Services.AddTransient<IGraphAppOnlyGroupsService, GraphGroupsService>();
            builder.Services.AddTransient<IGraphOrganisationService, GraphOrganisationService>();
            builder.Services.AddTransient<IGraphDirectoryRolesAppOnlyService, GraphDirectoryRolesService>();
            return builder;
        }

        /// <summary>
        /// Builds and configures Graph API services with delegated permissions in .net Core DI.
        /// </summary>
        /// <param name="builder">Function services builder</param>
        /// <param name="sqlConnectionString">SQL data base connection string</param>
        /// <returns></returns>
        public static IFunctionsHostBuilder AddGraphAPI(this IFunctionsHostBuilder builder, Action<GraphUserPasswordOptions> configureOptions)
        {
            builder.Services.Configure(configureOptions);

            builder.Services.AddSingleton<IGraphAuthProvider, GraphAuthProvider>();
            builder.Services.AddSingleton<IGraphClientProvider>((c) => new GraphClientProvider(c.GetService<IGraphAuthProvider>()));
            builder.Services.AddTransient<IGraphEmailService, GraphEmailService>();
            return builder;
        }
    }
}
