using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DocumentFormat.OpenXml.Spreadsheet;

namespace Nucleus.Modules.DataViewer.Models;

public class Results
{
  public List<Column> Columns { get; set; }
  public List<Row> Rows { get; set; }

  public object GetValue(string key, int rowIndex)
  {
    int columnIndex = this.Columns.IndexOf(this.Columns.Where(column => column.Key == key).FirstOrDefault());
    return this.Rows[rowIndex].Values[columnIndex];
  }

  public object GetValue(string key, Row row)
  {
    Column column = this.Columns.Where(column => column.Key == key).FirstOrDefault();

    if (column == null)
    {
      return null;
    }

    int columnIndex = this.Columns.IndexOf(column);

    if (columnIndex == -1)
    {
      return null;
    }

    if (String.IsNullOrEmpty(column.Format))
    {
      return row.Values[columnIndex];
    }
    else
    {
      object value = row.Values[columnIndex];
      if (value == null) return null;

      try
      {
        if (value is string stringValue) return String.Format(column.Format, stringValue);
        if (value is int intValue) return intValue.ToString(column.Format);
        if (value is long longValue) return longValue.ToString(column.Format);
        if (value is double doubleValue) return doubleValue.ToString(column.Format);
        if (value is decimal decimalValue) return decimalValue.ToString(column.Format);
        if (value is float floatValue) return floatValue.ToString(column.Format);
        if (value is bool boolValue) return boolValue ? "True" : "False";
        if (value is DateTime dateTimeValue) return dateTimeValue.ToString(column.Format);
        if (value is DateTimeOffset dateTimeOffsetValue) return dateTimeOffsetValue.ToString(column.Format);
        if (value is TimeSpan timeSpanValue) return timeSpanValue.ToString(column.Format);
      }
      catch (FormatException)
      {
        // If the format fails, return the original value
      }
      return value;
    }
  }
}



