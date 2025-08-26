using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Models;

namespace Nucleus.Modules.DataViewer.DataSources.WebApi;


[DisplayName("Web Api")]
public class WebApiDataSource : IDataSource
{
  private WebApiDataSourceSettings Settings { get; set; }
  private IRestApiClient RestApiClient { get; }

  public WebApiDataSource(IRestApiClient restApiClient, WebApiDataSourceSettings settings)
  {
    this.RestApiClient = restApiClient;
    this.Settings = settings;
  }

  public string SettingsPath => "/Extensions/DataViewer/DataSources/WebApi/Settings.cshtml";

  public Task<IDataSourceSettings> GetSettings(PageModule module)
  {
    WebApiDataSourceSettings settings = this.Settings;
    settings.GetSettings(module);
    return Task.FromResult(settings as IDataSourceSettings);
  }

  public Task UseSettings(IDataSourceSettings settings)
  {
    this.Settings = settings as WebApiDataSourceSettings;
    return Task.CompletedTask;
  }

  public Task SetSettings(PageModule module, IDataSourceSettings settings)
  {
    (settings as WebApiDataSourceSettings)?.SetSettings(module);
    return Task.CompletedTask;
  }

  public async Task<Models.Results> Execute(Dictionary<string, object> parameters)
  {
    Models.Results results = new();

    // convert parameters to string dictionary. we need to do this because the RestApiClient uses
    // <see cref="Microsoft.AspNetCore.Http.Extensions.QueryBuilder"/> which expects string keys and values.    
    Dictionary<string, string> requestParameters = parameters.ToDictionary(item => item.Key, item => item.Value?.ToString());

    var response = await this.RestApiClient.GetResponse
    (
      this.Settings.Endpoint,
      "",
      this.Settings.Method == "GET" ? System.Net.Http.HttpMethod.Get : System.Net.Http.HttpMethod.Post,
      "",
      requestParameters,
      CancellationToken.None
    );

    response.EnsureSuccessStatusCode();

    string result = await response.Content.ReadAsStringAsync();

    if (!string.IsNullOrEmpty(result))
    {
      Newtonsoft.Json.Linq.JToken document = JToken.Parse(result);
            
      IEnumerable<Newtonsoft.Json.Linq.JToken> dataSource =
        string.IsNullOrEmpty(this.Settings.Path) ?
          document :
          document.SelectTokens(this.Settings.Path);

      if (dataSource != null)
      {
        // get headings
        results.Columns = GetColumns(dataSource);

        // get values 
        results.Rows = dataSource.Select(inputRow => GetRow(inputRow)).ToList();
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

  private static Models.Row GetRow(JToken source)
  {
    IEnumerable<object> values = source
      .SelectMany
      (
        row => row.Children<Newtonsoft.Json.Linq.JToken>()
          .Select(child => GetValue(child))
      );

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
      //return source.Select(inputRow => GetRow(inputRow));

      default:
        return source.Value<object>();
    }
  }
}
