using Microsoft.Azure.Functions.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Azure.WebJobs.Host.Bindings;
using System;
using System.Linq;
using System.Security;

using Microsoft.Extensions.DependencyInjection;
using LH.Data;
using GraphAPI;
using SharePointAPI;
using LH.SecondaryFunctions.Services;
using LH.Shared;

[assembly: FunctionsStartup(typeof(LH.SecondaryFunctions.Startup))]

namespace LH.SecondaryFunctions
{
    public class Startup : FunctionsStartup
    {
        public override void Configure(IFunctionsHostBuilder builder)
        {
            var config = new ConfigurationBuilder()
                .AddEnvironmentVariables()
                .Build();
      
            builder.Services.Configure<ReportingSettings>(config.GetSection("Reporting"));

            //Graph API - access behalf of app 
            builder.AddGraphAPIAppOnly((s) => config.GetSection("Graph").Bind(s));
            //Graph API - access behalf of user 
            //builder.AddGraphAPI((settings) =>
            //{
            //    var section = config.GetSection("Graph");
            //    settings.Scopes = section.GetValue<string>("Scopes")?.Split(' ').Where(c => !string.IsNullOrEmpty(c)).ToArray() ?? new string[0];
            //    settings.AppId = section.GetValue<string>("AppId");
            //    settings.TenantId = section.GetValue<string>("TenantId");
            //    settings.LoginName = Environment.GetEnvironmentVariable("Graph:LoginName", EnvironmentVariableTarget.Process);
            //    var password = new SecureString();
            //    Environment.GetEnvironmentVariable("Graph:Password", EnvironmentVariableTarget.Process)?.ToCharArray().ToList().ForEach(c => password.AppendChar(c));
            //    settings.Password = password;
            //});

            //SharePoint API -access  behalf of app 
            builder.AddSharePointAPIMSALAppOnly((s) => config.GetSection("SP").Bind(s));
            builder.AddLHSql(config.GetConnectionString("LHConnectionString"));

            builder.Services.AddMemoryCache();
      
            builder.Services.AddTransient(typeof(ILoggerService<>), typeof(LoggerService<>));
            builder.Services.AddScoped<IUserNotificationService, UserNotificationService>();

            // for reporting
            builder.Services.AddTransient<IReportFileGenerationService, ReportFileGenerationService>();
            builder.Services.AddTransient<IReportingService, ReportingService>();

        }
    }
}