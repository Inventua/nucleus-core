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

/// <summary>
/// Data source that retrieves data from a Web (Http) Api endpoint.
/// </summary>
[DisplayName("Web Api")]
public class WebApiDataSource : IDataSource
{
  private WebApiDataSourceSettings Settings { get; set; }
  private IRestApiClient RestApiClient { get; }
  private DataViewerManager DataViewerManager { get; }

  private ICacheManager CacheManager { get; }

  private ParserFactory ParserFactory { get; }

  private Guid ModuleId { get; set; }

  public WebApiDataSource(DataViewerManager dataViewerManager, IRestApiClient restApiClient, ParserFactory parserFactory, WebApiDataSourceSettings settings, ICacheManager cacheManager)
  {
    this.DataViewerManager = dataViewerManager;
    this.RestApiClient = restApiClient;
    this.ParserFactory = parserFactory;
    this.Settings = settings;
    this.CacheManager = cacheManager;
  }

  public string SettingsPath => "/Extensions/DataViewer/DataSources/WebApi/Settings.cshtml";

  public async Task<IDataSourceSettings> GetSettings(PageModule module)
  {
    this.ModuleId = module.Id;

    WebApiDataSourceSettings settings = this.Settings;
    settings.GetSettings(module);
    settings.Headers = (await this.DataViewerManager.ListHeaders(module));

    return settings as IDataSourceSettings;
  }

  public Task UseSettings(IDataSourceSettings settings)
  {
    this.Settings = settings as WebApiDataSourceSettings;
    return Task.CompletedTask;
  }

  public async Task SetSettings(PageModule module, IDataSourceSettings settings)
  {
    WebApiDataSourceSettings webApiSettings = (settings as WebApiDataSourceSettings);
    if (webApiSettings != null)
    {
      // save settings
      webApiSettings.SetSettings(module);

      if (webApiSettings.Headers != null)
      {
        await this.DataViewerManager.SaveHeaders(module, webApiSettings.Headers.Where(header => !String.IsNullOrEmpty(header.Name)).ToList());
      }
    }

    this.CacheManager.DataViewerResultsCache().Clear();
  }

  private string GetCacheKey(Dictionary<string, object> parameters)
  {
    return GetCacheKey(this.ModuleId, parameters);
  }

  private string GetCacheKey(Guid moduleId, Dictionary<string, object> parameters)
  {
    string parms = string.Join(",", parameters.Select(parm => $"{parm.Key}={parm.Value}"));
    return $"{nameof(WebApiDataSource)}:{moduleId}{(String.IsNullOrEmpty(parms) ? "" : "," + parms)}";
  }

  public async Task<Models.Results> Execute(Dictionary<string, object> parameters)
  {
    if (this.ModuleId != Guid.Empty)
    {
      string key = GetCacheKey(parameters);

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

  internal async Task<System.Net.Http.HttpResponseMessage> GetRawData(Dictionary<string, object> parameters)
  {
    if (!String.IsNullOrEmpty(this.Settings.Endpoint))
    {
      // convert parameters to string dictionary. we need to do this because the RestApiClient uses
      // <see cref="Microsoft.AspNetCore.Http.Extensions.QueryBuilder"/> which expects string keys and values.    
      Dictionary<string, string> requestParameters = parameters.ToDictionary(item => item.Key, item => item.Value?.ToString());

      // handle parameter replacements in endpoint
      string endPoint = this.Settings.Endpoint;

      foreach (string param in requestParameters.Keys)
      {
        Boolean wasMatched = false;

        endPoint = System.Text.RegularExpressions.Regex.Replace(endPoint, $"{{{param}}}", (match) =>
        {
          wasMatched = true;
          return System.Net.WebUtility.UrlEncode(requestParameters[param]);
        });

        if (wasMatched)
        {
          // parameter was matched in endpoint, so it has been consumed. 
          // remove it from the request parameters.
          requestParameters.Remove(param);
        }
      }

      System.Net.Http.HttpResponseMessage response = await this.RestApiClient.GetResponse
      (
        endPoint,
        "",
        this.Settings.Method == "GET" ? System.Net.Http.HttpMethod.Get : System.Net.Http.HttpMethod.Post,
        "",
        request =>
        {
          request.Headers.UserAgent.ParseAdd("Nucleus CMS DataViewer Module");
          if (this.Settings.Headers != null)
          {
            foreach (Models.Header header in this.Settings.Headers.Where(header => !String.IsNullOrEmpty(header.Name) && !String.IsNullOrEmpty(header.Value)))
            {
              try
              {
                request.Headers.Add(header.Name, header.Value);
              }
              catch (Exception ex)
              {
                throw new InvalidOperationException($"Error setting Http header '{header.Name}' to '{header.Value}': {ex.Message}", ex);
              }
            }
          }
          return request;
        },
        requestParameters,
        CancellationToken.None
      );

      if (!response.IsSuccessStatusCode)
      {
        throw new InvalidOperationException($"Error retrieving data from Web API. Status code: {response.StatusCode} ({(int)response.StatusCode}). {await response.Content.ReadAsStringAsync()}");
      }

      return response;
    }

    return null;
  }

  private async Task<Models.Results> GetData(Dictionary<string, object> parameters)
  {
    Models.Results results = new();

    System.Net.Http.HttpResponseMessage response = await GetRawData(parameters);

    if (response != null)
    {
      // determine mime type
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
