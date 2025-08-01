using LH.SecondaryFunctions.Models;
using LH.Shared;

using OfficeOpenXml;

using System;
using System.Collections.Generic;
using System.Linq;

namespace LH.SecondaryFunctions.Services
{
    internal class ReportFileGenerationService : IReportFileGenerationService
    {
        private readonly ILoggerService<ReportFileGenerationService> log;
        public ReportFileGenerationService(ILoggerService<ReportFileGenerationService> log)
        {
            this.log = log;
            this.log.Prefix = "EXCEL_REPORT_FILE_GENERATION";
        }

        public byte[] GenerateReportFile<T>(List<T> items, string tableName, Dictionary<string, string> map) where T : class
        {
            this.log.LogInformation($"Report excel file creation started. Items for table:{items.Count}.");
            var table = this.ParseItemsToTable(items, tableName, map);
            return GenerateFile(table);
        }

        private byte[] GenerateFile(ExcelTable table)
        {
            this.log.LogInformation($"Excel table created. Table name:{table?.Name}. Columns count:{table?.TotalColumns}. Rows count:{table?.TotalRows}");

            if (table == null)
            {
                throw new ArgumentNullException("Excel table is null");
            }

            if (string.IsNullOrEmpty(table.Name))
            {
                throw new ArgumentNullException("Excel table name is null or empty");
            }

            var pack = new ExcelPackage();
            var worksheet = pack.Workbook.Worksheets.Add(table.Name);

            int colIndex = table.ColNumber;
            int rowIndex = table.RowNumber;

            if (table.Headers.Count > 0)
            {
                foreach (var header in table.Headers)
                {
                    worksheet.Cells[rowIndex, colIndex].Value = header;
                    colIndex++;
                }
                rowIndex++;
            }

            if (table.Rows.Count > 0)
            {
                foreach (var row in table.Rows)
                {
                    colIndex = 1;
                    foreach (var cell in row.Cells)
                    {
                        worksheet.Cells[rowIndex, colIndex].Value = cell.Value;
                        if (!string.IsNullOrEmpty(cell.Format))
                        {
                            worksheet.Cells[rowIndex, colIndex].Style.Numberformat.Format = cell.Format;
                        }
                        colIndex++;
                    }
                    rowIndex++;

                }
            }

            var range = new ExcelAddressBase(1, 1, table.TotalRows + 1, table.TotalColumns);
            worksheet.Tables.Add(range, table.Name.Replace(" ", string.Empty));

            worksheet.Cells.AutoFitColumns(20, 70);
            worksheet.Cells.Style.WrapText = true;

            this.log.LogInformation($"Excel file with table created");

            var content = pack.GetAsByteArray();
            pack.Dispose();
            this.log.LogInformation($"Excel file parsed to byte array! Length:{content.Length}");
            return content;
        }

        private ExcelTable ParseItemsToTable<T>(List<T> items, string tableName, Dictionary<string, string> map) where T : class
        {

            var headers = map.Keys.ToList();
            var table = new ExcelTable(tableName, headers);

            foreach (var item in items)
            {
                var cells = new List<ExcelCell>();
                headers.ForEach(c => cells.Add(new ExcelCell()));

                for (int i = 0; i < headers.Count; i++)
                {
                    try
                    {
                        string propertyName = map.GetValueOrDefault(headers[i]);
                        var cellValue = item?.GetType()?.GetProperty(propertyName)?.GetValue(item);
                        cells[i].Value = cellValue;
                        if (cellValue is DateTime)
                        {
                            cells[i].Format = "dd/MM/yyyy HH:mm";
                        }
                    }
                    catch (Exception ex)
                    {
                        this.log.LogWarning(ex, $"Cannot get value of '{headers[i]}' property. This property doesn't exist in '{item.GetType()}' model");
                    }
                }

                var row = new Models.ExcelRow(cells);
                table.SetRow(row);
            }

            return table;
        }
    }
}
