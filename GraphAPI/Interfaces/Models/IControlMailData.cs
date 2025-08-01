using System;

namespace GraphAPI
{
    /// <summary>
    /// Mail data
    /// </summary>
    public interface IControlMailData
    {
        /// <summary>
        /// Content of message
        /// </summary>
        string Body { get; set; }

        /// <summary>
        /// Does content have html format
        /// </summary>
        bool IsTextBody { get; set; }

        /// <summary>
        /// Message id from mailbox
        /// </summary>
        string MessageId { get; set; }

        //Email subject
        string Subject { get; set; }

        /// <summary>
        /// DateTime when message was received
        /// </summary>
        DateTime? ReceivedDateTime { get; set; }

        public Microsoft.Graph.FileAttachment ControlFileAttachment { get; set; }
    }
}