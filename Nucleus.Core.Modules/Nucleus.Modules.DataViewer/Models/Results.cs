using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DocumentFormat.OpenXml.Spreadsheet;

namespace Nucleus.Modules.DataViewer.Models;

public class Results
{
  public List<string> Keys { get; set; }
  public IEnumerable<Row> Rows { get; set; }
}

public class Row
{
  public IEnumerable<object> Values { get; set; } = [];
}
