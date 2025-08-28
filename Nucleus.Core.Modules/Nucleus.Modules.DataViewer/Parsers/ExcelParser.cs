using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Spreadsheet;
using Newtonsoft.Json.Linq;

namespace Nucleus.Modules.DataViewer.Parsers;

/// <summary>
/// Parser for Excel files which creates a <see cref="Models.Results"/> object from the headings and rows in the spreadsheet.
/// </summary>
public class ExcelParser : IParser
{
  public IEnumerable<string> SupportedMimeTypes => ["application/vnd.ms-excel", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"];

  /// <summary>
  /// Parse the Excel worksheet from the input stream, using the path to select the worksheet (path is the sheet name).
  /// </summary>
  /// <param name="path"></param>
  /// <param name="input"></param>
  /// <returns></returns>
  public Task<Models.Results> Parse(string path, System.IO.Stream input)
  {
    Models.Results results = new();
    
    using XLWorkbook workbook = new(input);
    
    IXLWorksheet worksheet = 
      string.IsNullOrEmpty(path) ? 
      workbook.Worksheets.First() : 
      workbook.Worksheets.Where(sheet => sheet.Name.Equals(path, StringComparison.OrdinalIgnoreCase)).FirstOrDefault();

    if (worksheet != null)
    {
      results.Columns =
      worksheet.FirstRow().Cells()
      .Select(cell => new Models.Column() { Key = cell.GetString() })
      .ToList();

      results.Rows =
        worksheet.Rows(2, worksheet.LastRowUsed().RowNumber())
          .Select(row => GetSpreadsheetRow(results.Columns, row))
          .Where(row => row.Values.Any(value => value != null))
          .ToList();
    }

    return Task.FromResult(results);
  }

  /// <summary>
  /// Create a row from the source data (spreadsheet row). We iterate through columns so that each results row has the same number and ordinal 
  /// position for values, even if some values are null.
  /// </summary>
  /// <param name="columns"></param>
  /// <param name="source"></param>
  /// <returns></returns>
  private Models.Row GetSpreadsheetRow(List<Models.Column> columns, IXLRow row)
  {
    List<object> values = [];

    foreach (var item in columns.Select((column, index) => new { column, index }))
    {
      object value = row.Cell(item.index + 1)?.Value;

      values.Add(value);
    }

    return new() { Values = values.ToList() };
  }
}
