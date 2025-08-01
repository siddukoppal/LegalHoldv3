using System;
using System.Collections.Generic;

namespace LH.SecondaryFunctions.Models
{
    internal class ExcelTable 
    {
        private readonly List<string> headers = new List<string>();
        private List<ExcelRow> rows = new List<ExcelRow>();

        public IList<string> Headers
        {
            get
            {
                return headers.AsReadOnly();
            }
        }

        public IList<ExcelRow> Rows
        {
            get
            {
                return rows.AsReadOnly();
            }
        }

        public string Name { get; }
        public int ColNumber { get; }
        public int RowNumber { get; }

        public int TotalRows
        {
            get
            {
                return rows.Count;
            }
        }
        public int TotalColumns
        {
            get
            {
                return headers.Count;
            }
        }

        public ExcelTable(string tableName, List<string> headers, int startColNumber = 1, int startRowNumber = 1)
        {
            this.headers = headers ?? throw new ArgumentNullException("List of headers in null");

            if (string.IsNullOrEmpty(tableName))
            {
                throw new ArgumentNullException("Excel table name is null or empty");
            }

            if (startColNumber < 1 || startRowNumber < 1)
            {
                throw new ArgumentException("Row and Column numbers of first cell must be more than 0");
            }

            if (tableName.Contains(" "))
            {
                throw new ArgumentException("tableName has places");
            }

            Name = tableName;
            ColNumber = startColNumber;
            RowNumber = startRowNumber;
        }

        public bool SetRow(ExcelRow row)
        {
            if (row.Cells.Count == headers.Count)
            {
                rows.Add(row);
                return true;
            }
            else
            {
                throw new System.Exception("Count of cell and count of headers are not match");
            }
        }
    }
}
