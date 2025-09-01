using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.StaticFiles;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Modules.DataViewer.Parsers;

namespace Nucleus.Modules.DataViewer.DataSources.WebApi;

[DisplayName("Web Api")]
public class WebApiDataSource : IDataSource
{
  private WebApiDataSourceSettings Settings { get; set; }
  private IRestApiClient RestApiClient { get; }

  private ICacheManager CacheManager { get; }

  private ParserFactory ParserFactory { get; }

  private Guid ModuleId { get; set; }

  public WebApiDataSource(IRestApiClient restApiClient, ParserFactory parserFactory, WebApiDataSourceSettings settings, ICacheManager cacheManager)
  {
    this.RestApiClient = restApiClient;
    this.ParserFactory = parserFactory;
    this.Settings = settings;
    this.CacheManager = cacheManager;
  }

  public string SettingsPath => "/Extensions/DataViewer/DataSources/WebApi/Settings.cshtml";

  public Task<IDataSourceSettings> GetSettings(PageModule module)
  {
    this.ModuleId = module.Id;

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
    if (this.ModuleId != Guid.Empty)
    {
      string key = $"{nameof(WebApiDataSource)}:{this.ModuleId}";

      return await this.CacheManager.DataViewerResultsCache().GetAsync(key, async key =>
      {
        return await GetData(parameters);
      });
    }
    else
    {
      return await GetData(parameters);
    }
  }

  private async Task<Models.Results> GetData(Dictionary<string, object> parameters)
  {
    Models.Results results = new();

    if (!String.IsNullOrEmpty(this.Settings.Endpoint))
    {
      // convert parameters to string dictionary. we need to do this because the RestApiClient uses
     // <see cref="Microsoft.AspNetCore.Http.Extensions.QueryBuilder"/> which expects string keys and values.    
      Dictionary<string, string> requestParameters = parameters.ToDictionary(item => item.Key, item => item.Value?.ToString());

      System.Net.Http.HttpResponseMessage response = await this.RestApiClient.GetResponse
      (
        this.Settings.Endpoint,
        "",
        this.Settings.Method == "GET" ? System.Net.Http.HttpMethod.Get : System.Net.Http.HttpMethod.Post,
        "",
        requestParameters,
        CancellationToken.None
      );

      response.EnsureSuccessStatusCode();

      string mimeType = response.Content.Headers.ContentType?.MediaType;
      if (mimeType == null || mimeType == "application/octet-stream")
      {
        new FileExtensionContentTypeProvider().TryGetContentType(response.Content.Headers.ContentDisposition.FileName, out mimeType);
      }

      results =  await this.ParserFactory.GetParser(mimeType)?.Parse(this.Settings.Path, await response.Content.ReadAsStreamAsync()) ?? new();
    }

    return results;
  }
}
