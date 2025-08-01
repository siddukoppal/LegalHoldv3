using System.Collections.Generic;

using GraphAPI;

namespace LH.Functions.Models
{
    public class TeamOwners
    {
        /// <summary>
        /// Team ad group display name
        /// </summary>
        public string DisplayName { get; set; }

        /// <summary>
        /// Team ad group id
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// List of team (ad group) owners 
        /// </summary>
        public List<IUserInfo> Owners { get; set; }
    }
}
