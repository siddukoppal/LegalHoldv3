using System.Collections.Generic;

namespace LH.SecondaryFunctions
{
    internal interface IReportFileGenerationService
    {
        byte[] GenerateReportFile<T>(List<T> items, string tableName, Dictionary<string, string> map) where T : class;
    }
}