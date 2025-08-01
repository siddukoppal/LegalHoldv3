using System.Linq;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;
using Microsoft.Graph;
using GraphAPI.Models;
using System.Collections.Generic;
using System;

namespace GraphAPI
{
    /// <summary>
    /// <inheritdoc cref="IGraphEmailService"/>    
    /// </summary>
    public class GraphEmailService : IGraphEmailService
    {


        private readonly IGraphServiceClient client;
        private readonly ILogger log;

        public IMailCreationData GetEmailCreationData
        {
            get
            {
                return new MailCreationData();
            }
        }

        public GraphEmailService(IGraphClientProvider provider, ILogger<GraphEmailService> log)
        {
            client = provider.Client;
            this.log = log;
        }
        //aaded by siddu
        //public GraphEmailService(IGraphAppOnlyClientProvider provider, ILogger<GraphEmailService> log)
        //{
        //    client = provider.Client;
        //    this.log = log;
        //}

        public Task SendMail(IMailCreationData emailCreation, bool sentEmailToSentItems = true)
        {
            return this.ExecuteMailSend(emailCreation, sentEmailToSentItems);
        }


        private async Task ExecuteMailSend(IMailCreationData emailCreation, bool sentEmailToSentItems = true)
        {
            IUserSendMailRequestBuilder messageBuilder = this.client.Me.SendMail(Build(emailCreation), sentEmailToSentItems);
            await messageBuilder.Request().PostAsync();
        }

        public async Task<IAttachmentMailData> GetLatestSpecificAttachment(DateTime since, DateTime until, string attachmentName, string sender = null)
        {
            var filter = $"receivedDateTime ge {since.ToGraphFormat()} and receivedDateTime lt {until.ToGraphFormat()} and hasAttachments eq true";

            var messages = await this.client.Me.Messages
             // var messages = await this.client.Users["legalhold.noreply@diageo.com"].Messages
             .Request()
             .Select("id,body,ReceivedDateTime,subject,sender,hasAttachments")
             .OrderBy("receivedDateTime")
             .Filter(filter)
             .Expand("attachments")
             .GetAsync();

            Message controlMessage=null;

            while (messages.Count > 0)
            {
                var results = messages.ToList();
                if (!string.IsNullOrEmpty(sender))
                {
                    results = results.Where(c => c.Sender.EmailAddress.Address.Equals(sender, StringComparison.InvariantCultureIgnoreCase)).ToList();
                }

                controlMessage = results.Where(e => e.Attachments.Where(c => c.Name.Equals(attachmentName, StringComparison.InvariantCultureIgnoreCase)).Any()).LastOrDefault();

                if (controlMessage != null)
                {
                    break;
                }

                if (messages.NextPageRequest != null)
                {
                    messages = await messages.NextPageRequest.GetAsync();
                }
                else
                {
                    break;
                }
            }

            if (controlMessage == null)
            {
                return null;
            }

            return new MailRequestData()
            {
                ReceivedDateTime = controlMessage.ReceivedDateTime?.DateTime,
                MessageId = controlMessage.Id,
                ContentBytes = ((FileAttachment)controlMessage.Attachments.First(c => c.Name.Equals(attachmentName, StringComparison.InvariantCultureIgnoreCase))).ContentBytes
            };

        }


        private Message Build(IMailCreationData data)
        {
            return new Message()
            {
                Body = new ItemBody()
                {
                    Content = data.Body,
                    ContentType = data.IsHTMLBody ? BodyType.Html : BodyType.Text
                },
                Subject = data.Subject,
                From = data.From != null ? new Recipient { EmailAddress = new EmailAddress { Address = data.From } } : null,
                ToRecipients = data.To.Select(c => new Recipient { EmailAddress = new EmailAddress { Address = c } })
            };
        }
    }
}
