using System;
using System.Collections.Generic;
using System.Linq;

namespace Nucleus.Modules.DataViewer.Parsers;

/// <summary>
/// Factory for obtaining an appropriate parser for a given MIME type.
/// </summary>
public class ParserFactory
{
  private List<IParser> Parsers { get; }

  public ParserFactory(IEnumerable<IParser> parsers)
  {
    this.Parsers = parsers.ToList();
  }

  public IParser GetParser(string mimeType)
  {
    return this.Parsers.FirstOrDefault(parser => parser.SupportedMimeTypes.Contains(mimeType, StringComparer.OrdinalIgnoreCase));
  }
}
