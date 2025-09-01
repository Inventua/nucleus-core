using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nucleus.Modules.DataViewer.Parsers;

/// <summary>
/// Parser for XML files which creates a <see cref="Models.Results"/> object from the elements and attributes in the XML.
/// </summary>
public class XmlParser : IParser
{
  public IEnumerable<string> SupportedMimeTypes => ["application/xml", "text/xml"];

  /// <summary>
  /// Parse the XML from the input stream, using the optional path to select nodes.
  /// </summary>
  /// <param name="path"></param>
  /// <param name="input"></param>
  /// <returns></returns>
  public async Task <Models.Results> Parse(string path, System.IO.Stream input)
  {
    Models.Results results = new();

    using System.IO.StreamReader reader = new(input);

    string content = await reader.ReadToEndAsync();

    if (!string.IsNullOrEmpty(content))
    {
      System.Xml.XmlDocument xmlDoc = new();
      xmlDoc.LoadXml(content);

      System.Xml.XmlNodeList nodes = String.IsNullOrEmpty(path) ? xmlDoc.FirstChild.ChildNodes : xmlDoc.SelectNodes(path);

      results.Columns = GetXmlColumns(nodes);
      results.Rows = nodes.OfType<System.Xml.XmlNode>().Select(node => GetXmlRow(results.Columns, node)).ToList();
    }

    return results;
  }


  /// <summary>
  /// Create columns from the source data.
  /// </summary>
  /// <param name="source"></param>
  /// <returns></returns>
  /// <remarks>
  /// We have to iterate through all rows to find all unique keys, because XML elements do not necessarily have 
  /// a full set of keys (attributes and elements) in each row.
  /// </remarks>
  private static List<Models.Column> GetXmlColumns(System.Xml.XmlNodeList source)
  {
    List<Models.Column> nodeColumns = source.OfType<System.Xml.XmlNode>()
      .SelectMany(node => node.ChildNodes.OfType<System.Xml.XmlNode>())
      .Select(node => node.Name)
      .Distinct()
      .Select(key => new Models.Column() { Key = key })
      .ToList();

    List<Models.Column> attributeColumns = source.OfType<System.Xml.XmlNode>()
      .SelectMany(node => node.Attributes.OfType<System.Xml.XmlAttribute>())
      .Select(attr => attr.Name)
      .Distinct()
      .Select(key => new Models.Column() { Key = key })
      .ToList();

    return attributeColumns.Concat(nodeColumns).ToList();
  }

  /// <summary>
  /// Create a row from the source data. We iterate through columns so that each row has the same number and ordinal position for values, 
  /// even if some values are null.
  /// </summary>
  /// <param name="columns"></param>
  /// <param name="source"></param>
  private static Models.Row GetXmlRow(List<Models.Column> columns, System.Xml.XmlNode source)
  {
    List<object> values = new();

    foreach (Models.Column column in columns)
    {
      object attrValue = source.Attributes.OfType<System.Xml.XmlAttribute>()
        .Where(child => child.Name == column.Key)
        .Select(child => child.InnerText as object)
        .FirstOrDefault();

      object nodeValue = source.ChildNodes.OfType<System.Xml.XmlNode>()
        .Where(child => child.Name == column.Key)
        .Select(child => child.InnerText as object)
        .FirstOrDefault();

      values.Add(attrValue ?? nodeValue);
    }

    return new() { Values = values.ToList() };
  }

}
