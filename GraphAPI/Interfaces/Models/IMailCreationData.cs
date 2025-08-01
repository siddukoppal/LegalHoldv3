using System.Collections.Generic;

namespace GraphAPI
{
    /// <summary>
    /// Describes message parameters for sending message through graph API
    /// <seealso cref="https://docs.microsoft.com/en-us/graph/api/resources/message?view=graph-rest-1.0"/>
    /// </summary>
    public interface IMailCreationData
    {
        /// <summary>
        /// Content of message (email)
        /// </summary>
        string Body { get; set; }
        /// <summary>
        /// Who send message (address)
        /// (if delegated permissions,current user mail or shared mailbox for him should be ).
        /// (if app only permissions, any user mail can be).
        /// </summary>
        string From { get; set; }

        /// <summary>
        /// Is content in HTML format
        /// </summary>
        bool IsHTMLBody { get; set; }

        /// <summary>
        /// Subject of message
        /// </summary>
        string Subject { get; set; }

        /// <summary>
        /// Set of recipients mails (addresses) of message
        /// </summary>
        List<string> To { get; set; }
    }
}