using Microsoft.Graph;

namespace GraphAPI
{
    /// <summary>   
    /// Providers graph client from Graph API SDK with app only permissions
    /// </summary>
    public interface IGraphAppOnlyClientProvider
    {
        /// <summary>
        /// Graph Client (MS Graph SDK)
        /// </summary>
        IGraphServiceClient Client { get;}

        /// <summary>
        /// Graph Client (MS Graph SDK) Beta
        /// </summary>
       // IGraphServiceClient BetaClient { get; }
    }
}
