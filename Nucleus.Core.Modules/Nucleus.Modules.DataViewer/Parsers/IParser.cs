using System.Collections.Generic;
using System.Threading.Tasks;

namespace Nucleus.Modules.DataViewer.Parsers;

/// <summary>
/// Interface for file parser implementations which create a <see cref="Models.Results"/> object from an input stream.
/// </summary>
public interface IParser
{
  /// <summary>
  /// Parse the input stream, using the optional path to select specific data within the stream.
  /// </summary>
  /// <param name="path"></param>
  /// <param name="input"></param>
  /// <returns></returns>
  Task<Models.Results> Parse(string path, System.IO.Stream input);

  /// <summary>
  /// A list of MIME types supported by this parser.
  /// </summary>
  IEnumerable<string> SupportedMimeTypes { get; }
}
