using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Nucleus.Modules.DataViewer.Parsers;

/// <summary>
/// Parser for CSV files which creates a <see cref="Models.Results"/> object from the headings and rows in the CSV.
/// </summary>
public class CsvParser : IParser
{
  public IEnumerable<string> SupportedMimeTypes => ["text/csv"];

  /// <summary>
  /// Parse the CSV content from the input stream. The path parameter is not used for CSV files.
  /// </summary>
  /// <param name="path"></param>
  /// <param name="input"></param>
  /// <returns></returns>
  public Task<Models.Results> Parse(string path, System.IO.Stream input)
  {
    Models.Results results = new();

    using System.IO.StreamReader reader = new(input);
    
    string firstLine = reader.ReadLine();
    if (firstLine != null)
    {
      // read headings  
      results.Columns = firstLine.Split(',').Select(cell => new Models.Column() { Key = cell.Trim() }).ToList();

      // read values 
      List<Models.Row> rows = new();
      while (!reader.EndOfStream)
      {
        string line = reader.ReadLine();
        if (line != null)
        {
          rows.Add(GetCsvRow(results.Columns, line));
        }
      }
      
      results.Rows = rows;
    }

    return Task.FromResult(results);
  }


  public Models.Row GetCsvRow(List<Models.Column> columns, string line)
  {
    List<object> values = [];

    string[] cells = line.Split(',', StringSplitOptions.None);

    foreach (var item in columns.Select((column, index) => new { column, index }))
    {
      if (cells.Length < item.index)
      {
        values.Add(null);
      }
      else
      {
        values.Add(cells[item.index] as object);
      }
    }

    return new() { Values = values.ToList() };
  }
}