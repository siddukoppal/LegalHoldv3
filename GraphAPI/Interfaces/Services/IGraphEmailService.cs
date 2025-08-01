using System;
using System.Threading.Tasks;

namespace GraphAPI
{
    /// <summary>
    /// Provides methods for working with messages
    /// </summary>
    public interface IGraphEmailService
    {
        IMailCreationData GetEmailCreationData { get; }

        Task<IAttachmentMailData> GetLatestSpecificAttachment(DateTime since, DateTime until, string attachmentName, string sender = null);

        /// <summary>
        /// Sends email
        /// </summary>
        /// <param name="emailCreation">Model for email sending</param>
        /// <param name="saveEmailToSentItems">if true, email will be stored in sent items of maibox, otherwise - not</param>
        /// <returns></returns>
        Task SendMail(IMailCreationData emailCreation, bool saveEmailToSentItems = true);
    }
}