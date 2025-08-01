using Microsoft.Graph;

namespace GraphAPI
{
    /// <summary>
    /// Graph Client Provider implementation.
    /// <inheritdoc cref="IGraphClientProvider"/>    
    /// </summary>
    public class GraphClientProvider : IGraphClientProvider, IGraphAppOnlyClientProvider
    {
        public IGraphServiceClient Client { get; }

        public GraphClientProvider(IGraphAuthProvider provider)
        {
            Client = new GraphServiceClient(new DelegateAuthenticationProvider(provider.AuthenticateRequestAsync), new HttpProvider());
        }

        public GraphClientProvider(IGraphAppOnlyAuthProvider provider)
        {
            Client = new GraphServiceClient(new DelegateAuthenticationProvider(provider.AuthenticateRequestAsync), new HttpProvider());
        }
    }
}
