namespace LH.SecondaryFunctions
{
    internal class NotificationSettings
    {
        /// <summary>
        /// Id of Azure group for getting members for notification
        /// </summary>
        public string NotificationGroupId { get; set; }

        /// <summary>
        /// Shared mailbox for user notification mails
        /// </summary>
        public string SharedMailbox { get; set; }
    }
}
