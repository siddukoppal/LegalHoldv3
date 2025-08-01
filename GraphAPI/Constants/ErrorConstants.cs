namespace GraphAPI
{
    /// <summary>
    /// Error and message constants for http provider
    /// </summary>
    internal static class ErrorConstants
    {
        internal static class Codes
        {
            internal static string GeneralException = "generalException";
            internal static string InvalidRequest = "invalidRequest";
            internal static string ItemNotFound = "itemNotFound";
            internal static string NotAllowed = "notAllowed";
            internal static string Timeout = "timeout";
            internal static string TooManyRedirects = "tooManyRedirects";
            internal static string TooManyRetries = "tooManyRetries";
            internal static string TooManyRetriesFormatString = "More than {0} retries encountered while sending the request.";
        }

        internal static class Messages
        {
            internal static string UnexpectedExceptionResponse = "Unexpected exception returned from the service.";
            internal static string LocationHeaderNotSetOnRedirect = "Location header not present in redirection response.";
            internal static string OverallTimeoutCannotBeSet = "Overall timeout cannot be set after the first request is sent.";
            internal static string UnexpectedExceptionOnSend = "An error occurred sending the request.";
            internal static string RequestTimedOut = "The request timed out.";
            internal static string TooManyRedirectsFormatString = "More than {0} redirects encountered while sending the request.";
            internal static string TooManyRequestsFormatString = "More than {0} requests encountered while sending the request.";
        }
    }
}
