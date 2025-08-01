using Newtonsoft.Json;

using System;

namespace LH.Functions.Models
{
    internal class TrackSpSiteFunctionParams
    {
        [JsonProperty("createdTimeUTC")]
        public DateTime? CreatedTimeUTC { get; set; }
        [JsonProperty("creatorEmail")]
        public string CreatorEmail { get; set; }
        [JsonProperty("creatorName")]
        public string CreatorName { get; set; }
        [JsonProperty("webDescription")]
        public string WebDescription { get; set; }
        [JsonProperty("webUrl")]
        public string WebUrl { get; set; }    
    }
}
