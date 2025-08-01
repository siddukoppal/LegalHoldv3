using System.Collections.Generic;

namespace LH.SecondaryFunctions.Models
{
        /// <summary>
        /// Describes Excel row
        /// </summary>
        internal class ExcelRow 
        {
            private readonly List<ExcelCell> cells = new List<ExcelCell>();


            /// <summary>
            /// Gets the cells.
            /// </summary>
            /// <value>
            /// The cells.
            /// </value>
            public IList<ExcelCell> Cells
            {
                get
                {
                    return cells.AsReadOnly();
                }
            }


            /// <summary>
            /// Initializes a new instance of the <see cref="ExcelRow"/> class.
            /// </summary>
            /// <param name="cells">The cells.</param>
            public ExcelRow(List<ExcelCell> cells)
            {
                this.cells = cells;
            }
        }
    }

