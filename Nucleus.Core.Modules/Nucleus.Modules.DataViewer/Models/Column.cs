using System;

namespace Nucleus.Modules.DataViewer.Models;

/// <summary>
/// A column definition for the data viewer. Defines the key, heading, format, alignment, visibility and sort order of a column.
/// </summary>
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

}
