using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.Graph;

namespace GraphAPI
{
    /// <inheritdoc cref="IGraphDirectoryRolesAppOnlyService"/>  
    internal class GraphDirectoryRolesService : IGraphDirectoryRolesAppOnlyService
    {
        private readonly IGraphServiceClient client;

        private const string graphFields = "id";

        public GraphDirectoryRolesService(IGraphAppOnlyClientProvider provider)
        {
            client = provider.Client;
        }
    
        public async Task<List<string>> GetDirectoryRolesIds()
        {

            var results = new List<string>();
            var rolesPage = await this.client.DirectoryRoles.Request().Select(graphFields).GetAsync();

            while (rolesPage.Count > 0)
            {
                results.AddRange(rolesPage.Select(c => c.Id));

                if (rolesPage.NextPageRequest != null)
                {
                    rolesPage = await rolesPage.NextPageRequest.GetAsync();
                }
                else
                {
                    break;
                }
            }

            return results;
        }
    }
}
