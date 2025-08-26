using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ClosedXML.Excel;
using Newtonsoft.Json.Linq;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Modules.DataViewer.Models;

namespace Nucleus.Modules.DataViewer.DataSources.File;

[DisplayName("File")]
public class FileDataSource : IDataSource
{
  public const string SETTINGS_VIEW = "/Extensions/DataViewer/DataSources/File/Settings.cshtml";

  private FileDataSourceSettings Settings { get; set; }


  private Context Context { get; }

  private IFileSystemManager FileSystemManager { get; }

  public string SettingsPath => SETTINGS_VIEW;

  public FileDataSource(Context context, IFileSystemManager fileSystemManager, FileDataSourceSettings settings)
  {
    this.Context = context;
    this.FileSystemManager = fileSystemManager;
    this.Settings = settings;
  }

  public async Task<IDataSourceSettings> GetSettings(PageModule module)
  {
    FileDataSourceSettings settings = this.Settings;
    await settings.GetSettings(module);

    if (settings.SelectedFile != null && settings.SelectedFile.Id != Guid.Empty)
    {
      settings.SelectedFile = await this.FileSystemManager.GetFile(this.Context.Site, settings.SelectedFile.Id);
    }

    return settings;
  }

  public Task SetSettings(PageModule module, IDataSourceSettings settings)
  {
    (settings as FileDataSourceSettings)?.SetSettings(module);
    return Task.CompletedTask;
  }

  public Task UseSettings(IDataSourceSettings settings)
  {
    this.Settings = settings as FileDataSourceSettings;
    return Task.CompletedTask;
  }

  public async Task<Results> Execute(Dictionary<string, object> parameters)
  {
    Results results = new();

    if (this.Settings.SelectedFile != null && this.Settings.SelectedFile.Id != Guid.Empty)
    {
      using System.IO.Stream input = await this.FileSystemManager.GetFileContents(this.Context.Site, this.Settings.SelectedFile);



      switch (this.Settings.SelectedFile.GetMIMEType(false))
      {
        case "application/json":
        {
          using System.IO.StreamReader reader = new(input);

          string content = await reader.ReadToEndAsync();
          if (!string.IsNullOrEmpty(content))
          {
            // use Json parsing code from WebApiDataSource
            return WebApi.WebApiDataSource.ParseJson(this.Settings.Path, content);
          }
          break;
        }

        case "application/xml":
        case "text/xml":
        {
          using System.IO.StreamReader reader = new(input);

          string content = await reader.ReadToEndAsync();

          if (!string.IsNullOrEmpty(content))
          {
            System.Xml.XmlDocument xmlDoc = new();
            xmlDoc.LoadXml(content);

            System.Xml.XmlNodeList nodes = null;
            if (!String.IsNullOrEmpty(this.Settings.Path))
            {
              nodes = xmlDoc.SelectNodes(this.Settings.Path);
            }
            else
            {
              nodes = xmlDoc.FirstChild.ChildNodes;
            }

            results.Columns = GetXmlColumns(nodes);
            results.Rows = nodes.OfType<System.Xml.XmlNode>().Select(node => GetXmlRow(results.Columns, node)).ToList();

            return results;
          }
          break;
        }

        case "text/csv":
        {
          using System.IO.StreamReader reader = new(input);
        
          string firstLine = reader.ReadLine();
          if (firstLine != null)
          {
            // read headings  
            results.Columns = firstLine.Split(',').Select(cell => new Models.Column() { Key = cell.Trim() }).ToList();
            
            // read values 
            List<Models.Row> rows = new();
            while (!reader.EndOfStream)
            {
              string line = reader.ReadLine();
              if (line != null)
              {
                rows.Add(new Models.Row() { Values = line.Split(',').Select(cell => cell.Trim() as object).ToList() });
              }
            }
            results.Rows = rows;

            return results;
          }

          break;
        }
        case "application/vnd.ms-excel":
        case "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet":
        {
          XLWorkbook workbook = new(input);

          IXLWorksheet worksheet = workbook.Worksheets.First();

          results.Columns =
            worksheet.FirstRow().Cells()
            .Select(cell => new Models.Column() { Key = cell.GetString() })
            .ToList();

          results.Rows =
            worksheet.Rows(2, worksheet.LastRowUsed().RowNumber())
            .Select(row => new Models.Row() { Values = row.Cells().Select(cell => cell.Value).ToList() })
            .Where(row => row.Values.Any(value => value != null))
            .ToList();
          return results;
        }
      }
    }

    return new Results();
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
  /// Create a row from the source data. We iterate through columns so that each row has the same number and ordinal position of values, 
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

    //IEnumerable<object> values = columns
    //  .Select(column => source.ChildNodes.OfType<System.Xml.XmlNode>()
    //    .Where(child => child.Name == column.Key)
    //    .Select(child => child.InnerText as object)
    //    .FirstOrDefault()
    //  );

    //IEnumerable<object> values = source.OfType<System.Xml.XmlNode>()
    //  .SelectMany
    //  (
    //    row => row.ChildNodes.OfType<System.Xml.XmlNode>()
    //      .Select(child => child.Value)
    //  );

    return new() { Values = values.ToList() };
  }


}
