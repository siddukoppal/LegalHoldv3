using System;

namespace LH.Shared { 
    /// <summary>
    /// Customized logging service
    /// </summary>
    /// <typeparam name="T">Type of service which uses logger</typeparam>
    public interface ILoggerService<T>
    {
        /// <summary>
        ///Prefix of every messages for particular instance of logger service
        /// </summary>
        string Prefix { set; }

        /// <summary>
        /// Logs data with Error severity
        /// </summary>
        /// <param name="ex">Exception</param>
        /// <param name="message">Custom message</param>
        /// <param name="userId">tracked id</param>
        /// <param name="requestId">id of tracked user record</param>
        void LogError(Exception ex, string message, string userId = null,  int? recordId = null);

        /// <summary>
        /// Logs data with Error severity
        /// </summary>
        /// <param name="ex">Exception</param>
        /// <param name="message">Custom message</param>
        void LogError(string message);

        /// <summary>
        /// Logs data with Error severity
        /// </summary>        
        /// <param name="message">Custom message</param>
        /// <param name="userId">tracked id</param>
        /// <param name="requestId">id of tracked user record</param>
        void LogError(string message, string userId = null,  int? recordId = null);

        /// <summary>
        /// Logs data with Information severity
        /// </summary>        
        /// <param name="message">Custom message</param>      
        void LogInformation(string message);

        /// <summary>
        /// Logs data with Information severity
        /// </summary>        
        /// <param name="message">Custom message</param>
        /// <param name="userId">tracked id</param>
        /// <param name="requestId">id of tracked user record</param>
        void LogInformation(string message, string userId = null,  int? recordId = null);

        /// <summary>
        /// Logs data with Warning severity
        /// </summary>
        /// <param name="ex">Exception</param>
        /// <param name="message">Custom message</param>
        /// <param name="userId">tracked id</param>
        /// <param name="requestId">id of tracked user record</param>
        void LogWarning(Exception ex, string message, string userId = null,  int? recordId = null);

        /// <summary>
        /// Logs data with Warning severity
        /// </summary>
        /// <param name="message">Custom message</param>
        void LogWarning(string message);

        /// <summary>
        /// Logs data with Warning severity
        /// </summary>
        /// <param name="message">Custom message</param>
        /// <param name="userId">tracked id</param>
        /// <param name="requestId">id of tracked user record</param>
        void LogWarning(string message, string userId = null,  int? recordId = null);
    }
}