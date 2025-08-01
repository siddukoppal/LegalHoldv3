using Microsoft.Graph;

using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace GraphAPI
{


    /// <summary>
    /// An <see cref="IHttpProvider"/> implementation using standard .NET libraries.
    /// </summary>
    internal class HttpProvider : IHttpProvider
    {
        private const int maxRedirects = 5;
        private const int maxAttempts = 11;

        internal bool disposeHandler;

        internal HttpClient httpClient;

        internal HttpMessageHandler httpMessageHandler;

        /// <summary>
        /// Constructs a new <see cref="HttpProvider"/>.
        /// </summary>
        /// <param name="serializer">A serializer for serializing and deserializing JSON objects.</param>
        public HttpProvider(ISerializer serializer = null)
            : this((HttpMessageHandler)null, true, serializer)
        {
        }

        /// <summary>
        /// Constructs a new <see cref="HttpProvider"/>.
        /// </summary>
        /// <param name="httpClientHandler">An HTTP client handler to pass to the <see cref="HttpClient"/> for sending requests.</param>
        /// <param name="disposeHandler">Whether or not to dispose the client handler on Dispose().</param>
        /// <param name="serializer">A serializer for serializing and deserializing JSON objects.</param>
        /// <remarks>
        ///     By default, HttpProvider disables automatic redirects and handles redirects to preserve authentication headers. If providing
        ///     an <see cref="HttpClientHandler"/> to the constructor and enabling automatic redirects this could cause issues with authentication
        ///     over the redirect.
        /// </remarks>
        public HttpProvider(HttpClientHandler httpClientHandler, bool disposeHandler, ISerializer serializer = null)
            : this((HttpMessageHandler)httpClientHandler, disposeHandler, serializer)
        {
        }

        /// <summary>
        /// Constructs a new <see cref="HttpProvider"/>.
        /// </summary>
        /// <param name="httpMessageHandler">An HTTP message handler to pass to the <see cref="HttpClient"/> for sending requests.</param>
        /// <param name="disposeHandler">Whether or not to dispose the client handler on Dispose().</param>
        /// <param name="serializer">A serializer for serializing and deserializing JSON objects.</param>
        internal HttpProvider(HttpMessageHandler httpMessageHandler, bool disposeHandler, ISerializer serializer)
        {
            this.disposeHandler = disposeHandler;
            this.httpMessageHandler = httpMessageHandler ?? new HttpClientHandler { AllowAutoRedirect = false };
            this.httpClient = new HttpClient(this.httpMessageHandler, this.disposeHandler);

            this.CacheControlHeader = new CacheControlHeaderValue { NoCache = true, NoStore = true };
            this.Serializer = serializer ?? new Serializer();
        }

        /// <summary>
        /// Gets or sets the cache control header for requests;
        /// </summary>
        public CacheControlHeaderValue CacheControlHeader
        {
            get
            {
                return this.httpClient.DefaultRequestHeaders.CacheControl;
            }

            set
            {
                this.httpClient.DefaultRequestHeaders.CacheControl = value;
            }
        }

        /// <summary>
        /// Gets or sets the overall request timeout.
        /// </summary>
        public TimeSpan OverallTimeout
        {
            get
            {
                return this.httpClient.Timeout;
            }

            set
            {
                try
                {
                    this.httpClient.Timeout = value;
                }
                catch (InvalidOperationException exception)
                {
                    throw new ServiceException(
                        new Error
                        {
                            Code = ErrorConstants.Codes.NotAllowed,
                            Message = ErrorConstants.Messages.OverallTimeoutCannotBeSet,
                        },
                        exception);
                }
            }
        }

        /// <summary>
        /// Gets a serializer for serializing and deserializing JSON objects.
        /// </summary>
        public ISerializer Serializer { get; private set; }

        /// <summary>
        /// Disposes the HttpClient and HttpClientHandler instances.
        /// </summary>
        public void Dispose()
        {
            if (this.httpClient != null)
            {
                this.httpClient.Dispose();
            }
        }

        /// <summary>
        /// Sends the request.
        /// </summary>
        /// <param name="request">The <see cref="HttpRequestMessage"/> to send.</param>
        /// <returns>The <see cref="HttpResponseMessage"/>.</returns>
        public Task<HttpResponseMessage> SendAsync(HttpRequestMessage request)
        {
            return this.SendAsync(request, HttpCompletionOption.ResponseContentRead, CancellationToken.None);
        }

        /// <summary>
        /// Sends the request.
        /// </summary>
        /// <param name="request">The <see cref="HttpRequestMessage"/> to send.</param>
        /// <param name="completionOption">The <see cref="HttpCompletionOption"/> to pass to the <see cref="IHttpProvider"/> on send.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> for the request.</param>
        /// <returns>The <see cref="HttpResponseMessage"/>.</returns>
        public async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            HttpCompletionOption completionOption,
            CancellationToken cancellationToken)
        {
            var response = await this.SendRequestAsync(request, completionOption, cancellationToken).ConfigureAwait(false);



            if (this.IsRedirect(response.StatusCode))
            {
                response = await this.HandleRedirect(response, completionOption, cancellationToken).ConfigureAwait(false);

                if (response == null)
                {
                    throw new ServiceException(
                        new Error
                        {
                            Code = ErrorConstants.Codes.GeneralException,
                            Message = ErrorConstants.Messages.LocationHeaderNotSetOnRedirect,
                        });
                }
            }
            else if (!response.IsSuccessStatusCode && this.ShouldRetry(response))
            {
                response = await this.SendRetryAsync(request, response, completionOption, cancellationToken).ConfigureAwait(false);
            }
            else if (!response.IsSuccessStatusCode && !this.IsRedirect(response.StatusCode))
                    {
                        using (response)
                        {
                            var errorResponse = await this.ConvertErrorResponseAsync(response).ConfigureAwait(false);
                            Error error = null;

                            if (errorResponse == null || errorResponse.Error == null)
                            {
                                if (response != null && response.StatusCode == HttpStatusCode.NotFound)
                                {
                                    error = new Error { Code = ErrorConstants.Codes.ItemNotFound };
                                }
                                else
                                {
                                    error = new Error
                                    {
                                        Code = ErrorConstants.Codes.GeneralException,
                                        Message = ErrorConstants.Messages.UnexpectedExceptionResponse,
                                    };
                                }
                            }
                            else
                            {
                                error = errorResponse.Error;
                            }

                            throw new ServiceException(error);
                        }
                    }

            return response;
        }

        internal async Task<HttpResponseMessage> HandleRedirect(
            HttpResponseMessage initialResponse,
            HttpCompletionOption completionOption,
            CancellationToken cancellationToken,
            int redirectCount = 0)
        {
            if (initialResponse.Headers.Location == null)
            {
                return null;
            }

            using (initialResponse)
            using (var redirectRequest = new HttpRequestMessage(initialResponse.RequestMessage.Method, initialResponse.Headers.Location))
            {
                // Preserve headers for the next request
                foreach (var header in initialResponse.RequestMessage.Headers)
                {
                    redirectRequest.Headers.Add(header.Key, header.Value);
                }

                var response = await this.SendRequestAsync(redirectRequest, completionOption, cancellationToken).ConfigureAwait(false);

                if (this.IsRedirect(response.StatusCode))
                {
                    if (++redirectCount > HttpProvider.maxRedirects)
                    {
                        throw new ServiceException(
                            new Error
                            {
                                Code = ErrorConstants.Codes.TooManyRedirects,
                                Message = string.Format(ErrorConstants.Messages.TooManyRedirectsFormatString, HttpProvider.maxRedirects)
                            });
                    }

                    return await this.HandleRedirect(response, completionOption, cancellationToken, redirectCount).ConfigureAwait(false);
                }

                return response;
            }
        }

        internal async Task<HttpResponseMessage> SendRequestAsync(
            HttpRequestMessage request,
            HttpCompletionOption completionOption,
            CancellationToken cancellationToken)
        {
            try
            {
                return await this.httpClient.SendAsync(request, completionOption, cancellationToken).ConfigureAwait(false);
            }
            catch (TaskCanceledException exception)
            {
                throw new ServiceException(
                        new Error
                        {
                            Code = ErrorConstants.Codes.Timeout,
                            Message = ErrorConstants.Messages.RequestTimedOut,
                        },
                        exception);
            }
            catch (Exception exception)
            {

                throw new ServiceException(
                        new Error
                        {
                            Code = ErrorConstants.Codes.GeneralException,
                            Message = ErrorConstants.Messages.UnexpectedExceptionOnSend,
                        },
                        exception);
            }
        }

        /// <summary>
        /// Converts the <see cref="HttpRequestException"/> into an <see cref="ErrorResponse"/> object;
        /// </summary>
        /// <param name="response">The <see cref="HttpResponseMessage"/> to convert.</param>
        /// <returns>The <see cref="ErrorResponse"/> object.</returns>
        private async Task<ErrorResponse> ConvertErrorResponseAsync(HttpResponseMessage response)
        {
            try
            {
                using (var responseStream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                {
                    return this.Serializer.DeserializeObject<ErrorResponse>(responseStream);
                }
            }
            catch (Exception)
            {
                // If there's an exception deserializing the error response return null and throw a generic
                // ServiceException later.
                return null;
            }
        }

        private bool IsRedirect(HttpStatusCode statusCode)
        {
            return (int)statusCode >= 300 && (int)statusCode < 400 && statusCode != HttpStatusCode.NotModified;
        }

        private async Task<HttpResponseMessage> SendRetryAsync(HttpRequestMessage request,
            HttpResponseMessage responseMessage,
            HttpCompletionOption completionOption,
            CancellationToken cancellationToken)
        {
            var retryCount = 1;
            HttpResponseMessage response = null;
            while (retryCount < maxAttempts)
            {
                int sleepTimeSeconds = (int)Math.Pow(2, retryCount);

                var retryAfter = responseMessage?.Headers?.RetryAfter;
                if (retryAfter != null && retryAfter.Date.HasValue)
                {
                    int pauseSeconds = (int)(retryAfter.Date.Value - DateTime.UtcNow).TotalSeconds;
                    if (pauseSeconds < sleepTimeSeconds)
                        pauseSeconds = sleepTimeSeconds;
                    Thread.Sleep(pauseSeconds * 1000);
                }
                else
                {
                    Thread.Sleep(sleepTimeSeconds * 1000);
                }
               
                response = await this.SendRequestAsync(await CloneAsync(request), completionOption, cancellationToken).ConfigureAwait(false);

                if (response.IsSuccessStatusCode)
                {
                    return response;
                }

                if(!this.ShouldRetry(response))
                {
                    break;
                }

                retryCount++;
            }
            var errorResponse = await this.ConvertErrorResponseAsync(response).ConfigureAwait(false);
            throw new ServiceException(errorResponse.Error);

        }


        /// <summary>
        /// Check the HTTP response's status to determine whether it should be retried or not.
        /// </summary>
        /// <param name="response">The <see cref="HttpResponseMessage"/>returned.</param>
        /// <returns></returns>
        private bool ShouldRetry(HttpResponseMessage response)
        {
            return (response.StatusCode == HttpStatusCode.Unauthorized ||
                response.StatusCode == HttpStatusCode.ServiceUnavailable ||
                response.StatusCode == HttpStatusCode.GatewayTimeout ||
                response.StatusCode == (HttpStatusCode)429);
        }


        async Task<HttpRequestMessage> CloneAsync(HttpRequestMessage originalRequest)
        {
            var newRequest = new HttpRequestMessage(originalRequest.Method, originalRequest.RequestUri);

            // Copy request headers.
            foreach (var header in originalRequest.Headers)
                newRequest.Headers.TryAddWithoutValidation(header.Key, header.Value);

            // Copy request properties.
            foreach (var property in originalRequest.Properties)
                newRequest.Properties.Add(property);

            // Set Content if previous request had one.
            if (originalRequest.Content != null)
            {
                // HttpClient doesn't rewind streams and we have to explicitly do so.
                await originalRequest.Content.ReadAsStreamAsync().ContinueWith(t => {
                    if (t.Result.CanSeek)
                        t.Result.Seek(0, SeekOrigin.Begin);

                    newRequest.Content = new StreamContent(t.Result);
                });

                // Copy content headers.
                if (originalRequest.Content.Headers != null)
                    foreach (var contentHeader in originalRequest.Content.Headers)
                        newRequest.Content.Headers.TryAddWithoutValidation(contentHeader.Key, contentHeader.Value);
            }

            return newRequest;
        }
    }
}