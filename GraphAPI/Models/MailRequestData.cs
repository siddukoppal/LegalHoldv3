using System;
namespace GraphAPI.Models
{
    /// <inheritdoc cref="IMessageBodyData"/>
    internal class MailRequestData : IAttachmentMailData
    {
        public byte[] ContentBytes { get; set; }
        public string MessageId { get; set; }
        public DateTime? ReceivedDateTime { get; set; }
    }
}
