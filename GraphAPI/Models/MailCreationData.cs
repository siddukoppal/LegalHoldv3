using System.Collections.Generic;

namespace GraphAPI.Models
{
    /// <inheritdoc cref="IMailCreationData"/>
    internal class MailCreationData : IMailCreationData
    {
        public string Body { get; set; }
        public bool IsHTMLBody { get; set; }
        public string From { get; set; }
        public List<string> To { get; set; }
        public string Subject { get; set; }
    }
}
