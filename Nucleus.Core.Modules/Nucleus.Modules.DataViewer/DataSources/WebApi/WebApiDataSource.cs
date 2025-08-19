using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Models;

namespace Nucleus.Modules.DataViewer.DataSources.WebApi;


[DisplayName("Web Api")]
public class WebApiDataSource : IDataSource
{
  private IOptions<WebApiDataSourceSettings> Options { get; }
  private IRestApiClient RestApiClient { get; }

  public WebApiDataSource(IRestApiClient restApiClient , IOptions<WebApiDataSourceSettings> options)
  {
    this.RestApiClient = restApiClient;
    this.Options = options;
  }

  public string SettingsPath => "/Extensions/DataViewer/DataSources/WebApi/Settings.cshtml";

  public IDataSourceSettings GetSettings(PageModule module)
  {
    this.Options.Value.GetSettings(module);
    return this.Options.Value;
  }

  public void SetSettings(PageModule module, IDataSourceSettings settings)
  {
    (settings as WebApiDataSourceSettings)?.SetSettings(module);
  }

  public async Task<Models.Results> Execute(object content)
  {
    Models.Results results = new();

    string result = await this.RestApiClient.GetResponseAsString
    (
      this.Options.Value.Endpoint,
      "",
      this.Options.Value.Method == "GET" ? System.Net.Http.HttpMethod.Get : System.Net.Http.HttpMethod.Post,
      "",
      null,
      CancellationToken.None
    );

    Newtonsoft.Json.Linq.JToken document = JToken.Parse(result);// Newtonsoft.Json.Linq.JObject.Parse(result);

    IEnumerable<Newtonsoft.Json.Linq.JToken> dataSource = 
      string.IsNullOrEmpty(this.Options.Value.Path) ?
        document :
        document.SelectTokens(this.Options.Value.Path);

    if (dataSource != null)
    {
      // get headings
      results.Keys = dataSource.SelectMany(row => row.Children<Newtonsoft.Json.Linq.JProperty>())
                    .Select(prop => prop.Name)
                    .Distinct()
                    .ToList();

      // get values 
      results.Rows = dataSource.Select(inputRow => GetRow(inputRow));
    }

    return results;
  }

  private Models.Row GetRow(JToken source)
  {
    IEnumerable<object> values = source.SelectMany(row => row.Children<Newtonsoft.Json.Linq.JToken>().Select(child => GetValue(child)));
    return new() { Values = values.ToList() };
  }

  private object GetValue(JToken source)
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
