using System.Collections.Generic;
using System.Net;

namespace LH.Functions.Models
{
    internal class QueueReplyRaw
    {
        public HttpStatusCode StatusCode { get; set; }
        public string Body { get; set; }
        public string Id { get; set; }
    }
}
