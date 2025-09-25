using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using static Nucleus.Modules.DataViewer.Models.Column;

namespace Nucleus.Modules.DataViewer;
public static  class ColumnExtensions
{

  /// <summary>
  /// Return true if the specified column has a heading that is not the special value "-".
  /// </summary>
  /// <param name="results"></param>
  /// <param name="key"></param>
  /// <returns></returns>
  public static Boolean HasHeading(this Models.Column column)
  {
    return !(column.Heading == "-");
  }

  /// <summary>
  /// Return the heading for the specified column key. If no heading is specified, the key is returned. If the heading is
  /// the special value "-", an empty string is returned.
  /// </summary>
  /// <param name="results"></param>
  /// <param name="key"></param>
  /// <returns></returns>
  public static string GetHeading(this Models.Column column)
  {
    // special value "-" means no heading
    if (column.Heading == "-") return "";
    
    return String.IsNullOrEmpty(column.Heading) ? column.Key : column.Heading;
  }

  public static string BuildCssClass(this Models.Column column)
  {
    List<string> result = [];

    switch (column.Alignment)
    {
      case Alignments.Left:
        result.Add("text-start");
        break;
      case Alignments.Center:
        result.Add("text-center");
        break;
      case Alignments.Right:
        result.Add("text-end");
        break;
    }

    if (!column.HasHeading())
    {
      result.Add("span-columns");
    }

    if (!String.IsNullOrEmpty(column.CssClass))
    {
      result.Add(column.CssClass);
    }

    return String.Join(' ', result);
  }

  public static string GetDefaultHeading(this Models.Column column)
  {
    // look for lowercase to uppercase transistions and add a space
    string defaultHeading = Regex.Replace(column.Key, "([a-z])([A-Z])", "$1 $2");

    // convert to title case
    return CultureInfo.CurrentCulture.TextInfo.ToTitleCase(defaultHeading.Replace("_", " ").Replace("-", " "));
  }

  public static string GetSuggestionsList(this Models.Column column)
  {
    if (column.Key.Contains("mail", StringComparison.OrdinalIgnoreCase))
    {
      return "column-email-formats";
    }
    return "column-general-formats";
  }
}
