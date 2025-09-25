using System;
using System.Collections.Generic;

namespace Nucleus.Modules.DataViewer.Models;

/// <summary>
/// A single row of data in a <see cref="Results"/> object. Values are ordered to match the columns in the Results.
/// </summary>
public class Row
{
  public List<object> Values { get; set; } = [];
}
