using System.Collections.Generic;
using System.Threading.Tasks;
using LH.Functions.Models;

namespace LH.Functions
{  
    internal interface ISharePointSitesAccessInformationService
    {
        Task RunSharePointSitesIdentitiesExtraction();
        List<SPSiteAccessInformation> GetExtractedSharePointSitesAccessInformation();
    }
}