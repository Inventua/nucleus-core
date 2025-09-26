using System;
using System.Linq;
using Nucleus.Extensions;
using Nucleus.Modules.DataViewer.Models;

namespace Nucleus.Modules.DataViewer;
public static  class ResultExtensions
{
  /// <summary>
  /// Return true if the specified column has a heading that is not the special value "-".
  /// </summary>
  /// <param name="results"></param>
  /// <param name="key"></param>
  /// <returns></returns>
  public static Boolean HasHeading(this Models.Results results, string key)
  {
    Column column = results.Columns.Where(column => column.Key == key).FirstOrDefault();

    return column.HasHeading();
  }

  /// <summary>
  /// Return the heading for the specified column key. If no heading is specified, the key is returned. If the heading is
  /// the special value "-", an empty string is returned.
  /// </summary>
  /// <param name="results"></param>
  /// <param name="key"></param>
  /// <returns></returns>
  public static string GetHeading(this Models.Results results, string key)
  {
    Column column = results.Columns.Where(column => column.Key == key).FirstOrDefault();
    return column.GetHeading();
  }

  /// <summary>
  /// Return the value for the specified column and row, specified by key and row index.
  /// </summary>
  /// <param name="key"></param>
  /// <param name="rowIndex"></param>
  /// <returns></returns>
  public static string GetValue(this Models.Results results, string key, int rowIndex)
  {
    int columnIndex = results.Columns.IndexOf(results.Columns.Where(column => column.Key == key).FirstOrDefault());
    return GetValue(results, key, results.Rows[rowIndex]);
  }

  /// <summary>
  /// Return the value for the specified column and row. The value is HTML-encoded, and formatted if a format is specified for the column.
  /// </summary>
  /// <param name="key"></param>
  /// <param name="row"></param>
  /// <returns></returns>
  /// <remarks>
  /// Format values "markdown", "html" and "raw" are special cases which are not HTML encoded.
  /// </remarks>
  public static string GetValue(this Models.Results results, string key, Row row)
  {
    Column column = results.Columns.Where(column => column.Key == key).FirstOrDefault();

    if (column == null)
    {
      return null;
    }

    int columnIndex = results.Columns.IndexOf(column);

    if (columnIndex == -1)
    {
      return null;
    }

    if (String.IsNullOrEmpty(column.Format))
    {
      return System.Net.WebUtility.HtmlEncode(row.Values[columnIndex].ToString());
    }
    else
    {
      object value = row.Values[columnIndex];
      if (value == null) return null;

      try
      {
        if (value is string stringValue) return HandleStringFormats(column, stringValue);

        if (value is int intValue) return HandleNumberFormats(column, intValue);
        if (value is long longValue) return HandleNumberFormats(column, longValue);
        if (value is double doubleValue) return HandleNumberFormats(column, doubleValue);
        if (value is decimal decimalValue) return HandleNumberFormats(column, (double)decimalValue);
        if (value is float floatValue) return HandleNumberFormats(column, floatValue);
        
        if (value is bool boolValue) return HandleBooleanFormats(column, boolValue);
        
        if (value is DateTime dateTimeValue) return HandleStringFormats(column, dateTimeValue.ToString(column.Format));
        if (value is DateTimeOffset dateTimeOffsetValue) return HandleStringFormats(column, dateTimeOffsetValue.ToString(column.Format));
        if (value is TimeSpan timeSpanValue) return HandleStringFormats(column, timeSpanValue.ToString(column.Format));
      }
      catch (FormatException)
      {
        // If the format fails, return the original value
      }
      return value.ToString();
    }
  }

  private static string HandleBooleanFormats(Column column, Boolean value)
  {
    if (column.Format.Equals("YesNo", StringComparison.OrdinalIgnoreCase))
    {
      return value ? "Yes" : "No";
    }
    
    return value ? "True" : "False";
  }

  private static string HandleStringFormats(Column column, string value)
  {
    if (column.Format.Equals("markdown", StringComparison.OrdinalIgnoreCase))
    {
      // format "markdown" specifies that the result should not converted from MarkDown to Html. The result is not html-encoded.
      return Nucleus.Extensions.ContentExtensions.ToHtml(value, "text/markdown");
    }
    else if (column.Format.Equals("htmlencoded", StringComparison.OrdinalIgnoreCase))
    {
      // format "encoded html" specifies that the result should be html-deencoded. The original content is treated
      // as HTML-encoded Html.
      return System.Net.WebUtility.HtmlDecode(value);
    }
    else if (column.Format.Equals("html", StringComparison.OrdinalIgnoreCase))
    {
      // format "html" specifies that the result should not be html-encoded. The original content is assumed to already be Html
      return value;
    }
    else if (column.Format.Equals("raw", StringComparison.OrdinalIgnoreCase))
    {
      // format "raw" specifies that the result should not be html-encoded
      return value;
    }
    else if (column.Format.Equals("url", StringComparison.OrdinalIgnoreCase))
    {
      // format "url" specifies that the result is a URL and should be rendered as a clickable link
      string encodedUrl = System.Net.WebUtility.HtmlEncode(value);
      return $"<a href=\"{encodedUrl}\">{encodedUrl}</a>";
    }
    else if (column.Format.StartsWith("url:", StringComparison.OrdinalIgnoreCase))
    {
      return HandleUrl(column, value);
      ////string[] format = column.Format.Substring("url:".Length).Trim().Split(",");
      ////string urlFormat = format.Length > 0 ? format[0].Trim() : "{0}";
      ////string linkText = format.Length > 1 ? format[1].Trim() : null;

      ////if (String.IsNullOrEmpty(urlFormat)) urlFormat = "{0}";

      ////// format "url" specifies that the result is a URL and should be rendered as a clickable link
      ////string encodedUrl = System.Net.WebUtility.HtmlEncode(String.Format(urlFormat, System.Net.WebUtility.HtmlEncode(value)));
      ////return $"<a href=\"{encodedUrl}\">{(String.IsNullOrEmpty(linkText) ? encodedUrl : linkText)}</a>";
    }
    else if (column.Format.Equals("email", StringComparison.OrdinalIgnoreCase))
    {
      // format "email" specifies that the result is an email address and should be rendered as a clickable mailto link
      string encodedEmail = System.Net.WebUtility.HtmlEncode(value);
      return $"<a href=\"mailto:{encodedEmail}\">{encodedEmail}</a>";
    }
    else
    {
      return String.Format(column.Format, System.Net.WebUtility.HtmlEncode(value));
    }
  }

  private static string HandleNumberFormats(Column column, double value)
  {
    if (column.Format.StartsWith("url:", StringComparison.OrdinalIgnoreCase))
    {
      return HandleUrl(column, value.ToString());
      ////string urlFormat = column.Format.Substring("url:".Length).Trim();
      ////// format "url" specifies that the result is a URL and should be rendered as a clickable link
      ////string encodedUrl = System.Net.WebUtility.HtmlEncode(String.Format(urlFormat, value.ToString()));
      ////return $"<a href=\"{encodedUrl}\">{encodedUrl}</a>";
    }
    else if (column.Format.Equals("filesize", StringComparison.OrdinalIgnoreCase))
    {
      return ((long)value).FormatFileSize();
    }
    else
    {
      return value.ToString(column.Format);
    }
  }

  private static string HandleUrl(Column column, string value)
  {
    string[] format = column.Format.Substring("url:".Length).Trim().Split(",");
    string urlFormat = format.Length > 0 ? format[0].Trim() : "{0}";
    string linkText = format.Length > 1 ? format[1].Trim() : null;

    if (String.IsNullOrEmpty(urlFormat)) urlFormat = "{0}";

    // format "url" specifies that the result is a URL and should be rendered as a clickable link
    string encodedUrl = System.Net.WebUtility.HtmlEncode(String.Format(urlFormat, System.Net.WebUtility.HtmlEncode(value)));
    return $"<a href=\"{encodedUrl}\">{(String.IsNullOrEmpty(linkText) ? encodedUrl : linkText)}</a>";
  }

}
