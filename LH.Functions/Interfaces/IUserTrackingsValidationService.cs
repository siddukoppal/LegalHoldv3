using System;
using System.Threading.Tasks;

using LH.Functions.Models;

namespace LH.Functions
{
    /// <summary>
    /// Provides methods for reading and validation stored requests in database
    /// </summary>
    internal interface IUserTrackingsValidationService
    {
        Task<ValidationResults> ValidateAllActiveTrackings();
        Task<ValidationResults> ValidateAllTrackingsForActivation();
    }
}