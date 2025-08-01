using System.Net.Http;
using System.Threading.Tasks;

namespace GraphAPI
{
    /// <summary>   
    /// Providers graph client from Graph API SDK with app only permissions
    /// </summary>
    public interface IGraphAppOnlyAuthProvider
    {
        /// <summary>
        /// Injects Authorization header into request message
        /// </summary>
        /// <param name="request">Current request message</param>
        /// <returns></returns>
        Task AuthenticateRequestAsync(HttpRequestMessage request);
    }
}
