using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Nucleus.Modules.DataViewer.Models;
public class Column
{
  public enum Alignments
  {
    None  =0,
    Left = 1,
    Center = 2,
    Right = 3
  }

  public Guid ModuleId { get; set; } 

  public string Key { get; set; }

  public Boolean IsVisible { get; set; } = true;

  public string Heading { get; set; }

  public string Format { get; set; } = "";

  public string CssClass { get; set; } 

  public Alignments Alignment { get; set; } = Alignments.None;

  public int SortOrder { get; set; }

  public bool IsDeleted { get; set; } = false;

  public string BuildCssClass()
  {
    List<string> result = [];

    switch (this.Alignment)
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

    if (!String.IsNullOrEmpty(this.CssClass))
    {
      result.Add(this.CssClass);
    }

    return String.Join(' ', result);
  }

  public string GetDefaultHeading()
  {
    // look for lowercase to uppercase transistions and add a space
    string defaultHeading = Regex.Replace(this.Key, "([a-z])([A-Z])", "$1 $2");
      //.Select((character, index) => index > 0 && char.IsUpper(character) ? " " + character : character.ToString())
      //.Aggregate(new StringBuilder(), (builder, character) => builder.Append(character))
      //.ToString();

    // convert to title case
    return CultureInfo.CurrentCulture.TextInfo.ToTitleCase(defaultHeading.Replace("_", " ").Replace("-", " "));
  }
}
