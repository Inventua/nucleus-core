using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Nucleus.Extensions.Logging;

namespace Nucleus.Modules.DataViewer.Parsers;

/// <summary>
/// Parser for XML files which creates a <see cref="Models.Results"/> object from the elements and attributes in the XML.
/// </summary>
public class XmlParser : IParser
{
  public IEnumerable<string> SupportedMimeTypes => ["application/xml", "text/xml"];

  private ILogger<XmlParser> Logger { get; }

  public XmlParser(ILogger<XmlParser> logger)
  {
    this.Logger = logger;
  }

  /// <summary>
  /// Parse the XML from the input stream, using the optional path to select nodes.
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
      System.Xml.XmlDocument xmlDoc = new();
      xmlDoc.LoadXml(content);

      try
      {
        System.Xml.XmlNodeList nodes = String.IsNullOrEmpty(path) ? xmlDoc.FirstChild.ChildNodes : xmlDoc.SelectNodes(path);

        results.Columns = GetXmlColumns(nodes);
        results.Rows = nodes.OfType<System.Xml.XmlNode>().Select(node => GetXmlRow(results.Columns, node)).ToList();

        ////System.Xml.Linq.XDocument xDocument = System.Xml.Linq.XDocument.Parse(content);
        ////System.Xml.Linq.XElement xElement = GetXElement(xDocument, path);

        //results.Columns = GetXmlColumns(xElement);
        //results.Rows = xElement.Nodes().OfType<System.Xml.Linq.XElement>().Select(node => GetXmlRow(results.Columns, node)).ToList();
      }
      catch (Exception ex) when (ex is System.Xml.XPath.XPathException || ex is InvalidOperationException)
      {
        this.Logger.LogError("Invalid XPath expression: {path}. Error: {message}", path, ex.Message);
      }
      catch (Exception ex)
      {
        this.Logger.LogError("Error parsing XML: {message}", ex.Message);
      }
    }

    return results;
  }

  /////// <summary>
  /////// Create columns from the source data.
  /////// </summary>
  /////// <param name="source"></param>
  /////// <returns></returns>
  /////// <remarks>
  /////// Select all unique element names and attribute names from the source XML element and create a list of columns.
  /////// </remarks>
  ////private static List<Models.Column> GetXmlColumns(System.Xml.Linq.XElement source)
  ////{
  ////  // List<Models.Column> columns = source?.Descendants()
  ////  List<Models.Column> columns = source?.Elements()
  ////    .SelectMany
  ////    (
  ////      node => new[] { node.Name.LocalName }
  ////      .Concat(node.Attributes()
  ////      .Select(attribute => attribute.Name.LocalName))
  ////    )
  ////    .Distinct()
  ////    .Select(key => new Models.Column() { Key = key })
  ////    .ToList();

  ////  return columns;
  ////}

  /////// <summary>
  /////// Create a row of values by matching the column name to return element node value (inner text), attribute name, child element name or the element itself.
  /////// </summary>
  /////// <param name="columns"></param>
  /////// <param name="source"></param>
  ////private static Models.Row GetXmlRow(List<Models.Column> columns, System.Xml.Linq.XElement source)
  ////{
  ////  List<object> values = new();

  ////  foreach (Models.Column column in columns)
  ////  {
  ////    // Retrieves the inner text of the element.
  ////    object nodeValue =
  ////      source.Element(column.Key)
  ////      ?.Nodes().OfType<System.Xml.Linq.XText>()
  ////      ?.FirstOrDefault(nodeText => !string.IsNullOrWhiteSpace(nodeText.Value));

  ////    // Retrieves the value of the attribute.
  ////    object attrValue = source.Attributes()
  ////      .Where(attribute => attribute.Name.LocalName == column.Key)
  ////      .Select(attribute => attribute.Value as object)
  ////      .FirstOrDefault();

  ////    // Retrieves the concatenated outerxml of all child nodes.
  ////    object childrenValue = 
  ////      source.Name.LocalName == column.Key ? 
  ////      string.Concat(source.Elements()?.Select(node => node.ToString() as object)) : 
  ////      null;

  ////    // Retrieves the XML element as a string if there are no child nodes or attributes with the same name as the column key.
  ////    object elementValue = source.Name.LocalName == column.Key ? source.ToString() as object :  null;

  ////    object value = nodeValue ?? attrValue ?? childrenValue ?? elementValue ?? "";

  ////    values.Add(value);
  ////  }

  ////  return new() { Values = values.ToList() };
  ////}

  /////// <summary>
  /////// Evaluates the path and returns an XElement node.
  /////// </summary>
  /////// <param name="document"></param>
  /////// <param name="path"></param>
  /////// <returns></returns>
  ////private static System.Xml.Linq.XElement GetXElement(System.Xml.Linq.XDocument document, string path)
  ////{
  ////  System.Xml.Linq.XElement? xElement = ((IEnumerable)document.XPathEvaluate(path))
  ////                   .OfType<System.Xml.Linq.XElement>()
  ////                   .FirstOrDefault();

  ////  return (xElement == null ? document.Root : document.XPathSelectElement(path));
  ////}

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
    List<object> values = [];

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
