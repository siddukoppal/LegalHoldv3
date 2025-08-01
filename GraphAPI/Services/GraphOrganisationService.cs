using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.Graph;

namespace GraphAPI
{
    /// <inheritdoc cref="IGraphOrganisationService"/>  
    internal class GraphOrganisationService : IGraphOrganisationService
    {
        private readonly IGraphServiceClient client;

        private const string graphFields = "id";

        public GraphOrganisationService(IGraphAppOnlyClientProvider provider)
        {
            client = provider.Client;
        }

        public async Task<List<SubscribedSku>> GetSubscribedSKUs()
        {
            var results = new List<SubscribedSku>();

            // at the time of writing, OData queries are not supported by this endpoint: https://docs.microsoft.com/en-us/graph/api/subscribedsku-get?view=graph-rest-1.0&tabs=http
            var subscribedSKUs = await this.client.SubscribedSkus.Request().GetAsync();

            while (subscribedSKUs.Count > 0)
            {
                results.AddRange(subscribedSKUs);

                if (subscribedSKUs.NextPageRequest != null)
                {
                    subscribedSKUs = await subscribedSKUs.NextPageRequest.GetAsync();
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
