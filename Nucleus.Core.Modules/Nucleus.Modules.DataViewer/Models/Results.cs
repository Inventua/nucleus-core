using System;
using System.Collections.Generic;

namespace Nucleus.Modules.DataViewer.Models;

/// <summary>
/// Results object containing columns and rows of data. The Results object is created by a <see cref="Parsers.IParser"/> implementation using 
/// data supplied by a <see cref="DataSources.IDataSource"/> implementation.
/// </summary>
public class Results
{
  public List<Column> Columns { get; set; }
  public List<Row> Rows { get; set; }
}

