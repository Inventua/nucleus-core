using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace Nucleus.Modules.DataViewer.Parsers;

/// <summary>
/// Parser for JSON files which creates a <see cref="Models.Results"/> object from the properties and rows in the JSON.
/// </summary>
public class JsonParser : IParser
{
  public IEnumerable<string> SupportedMimeTypes => ["application/json"];

  /// <summary>
  /// Parse the JSON from the input stream, using the optional path (JsonPath) to select tokens.
  /// </summary>
  /// <param name="path"></param>
  /// <param name="input"></param>
  /// <returns></returns>
  public async Task<Models.Results> Parse(string path, System.IO.Stream input)
  {
    Models.Results results = new();

    using System.IO.StreamReader reader = new(input);

    string content = await reader.ReadToEndAsync();
    
    if (!string.IsNullOrEmpty(content))
    { 
      Newtonsoft.Json.Linq.JToken document = JToken.Parse(content);

      // select the data source based on the path
      IEnumerable<Newtonsoft.Json.Linq.JToken> dataSource =
        string.IsNullOrEmpty(path) ? document :
        (path == "$.*" && document is JArray) ? document.SelectTokens("$[*]") : document.SelectTokens(path);

      //IEnumerable<Newtonsoft.Json.Linq.JToken> dataSource =
      //  string.IsNullOrEmpty(path) ?
      //  document :
      //  document.SelectTokens(path);

      if (dataSource != null)
      {
        // get headings
        results.Columns = GetColumns(dataSource);

        // get values 
        results.Rows = dataSource.Select(inputRow => GetRow(results.Columns, inputRow)).ToList();
      }
    }

    return results;
  }

  /// <summary>
  /// Create columns from the source data.
  /// </summary>
  /// <param name="source"></param>
  /// <returns></returns>
  /// <remarks>
  /// We have to iterate through all rows to find all unique keys, because JSON entities do not necessarily have 
  /// a full set of keys in each row.
  /// </remarks>
  private static List<Models.Column> GetColumns(IEnumerable<JToken> source)
  {
    return source
      .SelectMany(row => row.Children<Newtonsoft.Json.Linq.JProperty>())
      .Select(prop => prop.Name)
      .Distinct()
      .Select(key => new Models.Column() { Key = key })
      .ToList();
  }

  /// <summary>
  /// Create a row from the source data. We iterate through columns so that each row has the same number and ordinal position for values, 
  /// even if some values are null.
  /// </summary>
  /// <param name="columns"></param>
  /// <param name="source"></param>
  /// <returns></returns>
  private static Models.Row GetRow(IEnumerable<Models.Column> columns, JToken source)
  {
    List<object> values = [];

    foreach (Models.Column column in columns)
    {
      JToken propValue = source.Children<Newtonsoft.Json.Linq.JToken>()
        .Where(child => (child is Newtonsoft.Json.Linq.JProperty prop) && prop.Name == column.Key)
        .FirstOrDefault();

      values.Add(GetValue(propValue.First));      
    }

    return new() { Values = values.ToList() };
  }

  private static object GetValue(JToken source)
  {
    if (source == null) return null;
    
    switch (source.Type)
    {
      case JTokenType.Object:
        return source.Value<object>();

      case JTokenType.Array:
        // output array values as a comma-separated string
        return string.Join(", ", source.Select(item => GetValue(item)));

      case JTokenType.Integer:
        return source.Value<int>();

      case JTokenType.Float:
        return source.Value<float>();

      case JTokenType.String:
        return source.Value<string>();

      case JTokenType.Boolean:
        return source.Value<Boolean>();

      case JTokenType.Date:
        return source.Value<DateTime>();

      case JTokenType.Guid:
        return source.Value<Guid>();

      case JTokenType.TimeSpan:
        return source.Value<TimeSpan>();

      default:        
        return source.Value<object>();
    }
  }
}
