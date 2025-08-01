using System;

namespace GraphAPI
{
    /// <summary>
    /// Mail data
    /// </summary>
    public interface IAttachmentMailData
    {
        public byte[] ContentBytes { get; set; }

        /// <summary>
        /// Message id from mailbox
        /// </summary>
        string MessageId { get; set; }
        
        /// <summary>
        /// DateTime when message was received
        /// </summary>
        DateTime? ReceivedDateTime { get; set; }        
    }
}