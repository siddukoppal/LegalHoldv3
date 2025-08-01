using System.Collections.Generic;
using System;

namespace LH.Functions
{
    /// <summary>
    /// Data parsing extensions
    /// </summary>
    internal static class DataExtensions
    {
        /// <summary>
        /// Split List collection on pages by page size
        /// </summary>
        /// <typeparam name="T">Type of items</typeparam>
        /// <param name="items">Collection of items</param>
        /// <param name="nSize">Page size</param>
        /// <returns></returns>
        public static IEnumerable<List<T>> SplitList<T>(this List<T> items, int nSize = 15)
        {
            for (int i = 0; i < items.Count; i += nSize)
            {
                yield return items.GetRange(i, Math.Min(nSize, items.Count - i));
            }
        }      
    }
}
