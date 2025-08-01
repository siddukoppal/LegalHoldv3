using System.Collections.Generic;
using System.Threading.Tasks;

namespace GraphAPI
{
    /// <summary>
    /// Provides methods for working with AAD directory roles
    /// </summary>
    public interface IGraphDirectoryRolesAppOnlyService
    {
        /// <summary>
        /// Gets ids of all directory roles (not template ids)
        /// </summary>
        /// <returns></returns>
        Task<List<string>> GetDirectoryRolesIds();
    }
}