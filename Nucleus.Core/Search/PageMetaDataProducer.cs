using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Search;
using Nucleus.Extensions;
using Nucleus.Extensions.Authorization;
using Nucleus.Extensions.Logging;

namespace Nucleus.Core.Search;

public class PageMetaDataProducer : IContentMetaDataProducer
{
  private ISearchIndexHistoryManager SearchIndexHistoryManager { get; }
  private IPageManager PageManager { get; }
  private IFileSystemManager FileSystemManager { get; }
  private IApiKeyManager ApiKeyManager { get; }
  private ILogger<PageMetaDataProducer> Logger { get; }
  private HttpClient HttpClient { get; }
  private Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider ExtensionProvider { get; } = new();

  public PageMetaDataProducer(HttpClient httpClient, ISearchIndexHistoryManager searchIndexHistoryManager, IPageManager pageManager, IFileSystemManager fileSystemManager, IApiKeyManager apiKeyManager, ILogger<PageMetaDataProducer> logger)
  {
    this.SearchIndexHistoryManager = searchIndexHistoryManager;
    this.PageManager = pageManager;
    this.FileSystemManager = fileSystemManager;
    this.ApiKeyManager = apiKeyManager;
    this.HttpClient = httpClient;
    this.Logger = logger;
  }

  public async override IAsyncEnumerable<ContentMetaData> ListItems(Site site)
  {
    //List<ContentMetaData> results = new();
    ApiKey apiKey = null;
    Boolean indexPublicPagesOnly = false;

    if (site.DefaultSiteAlias == null)
    {
      this.Logger.LogWarning("Site '{siteId}' skipped because it does not have a default alias.", site.Id);
    }
    else
    {
      if (site.SiteSettings.TryGetValue(Site.SiteSearchSettingsKeys.APIKEY_ID, out Guid result))
      {
        apiKey = await this.ApiKeyManager.Get(result);
      }

      site.SiteSettings.TryGetValue(Site.SiteSearchSettingsKeys.INDEX_PUBLIC_PAGES_ONLY, out indexPublicPagesOnly);

      foreach (Page page in (await this.PageManager.List(site)).Where(page => !page.Disabled))
      {
        if (!page.IncludeInSearch)
        {
          Logger.LogInformation("Skipping page '{pageId}' [{pageName}] because its 'Include in search' setting is false.", page.Id, page.Name);
        }
        else
        {
          if (!indexPublicPagesOnly || page.Permissions.Where(permission => permission.IsPageViewPermission() && permission.IsAccessAllowed()).Any())
          {
            SearchIndexHistory historyItem = await this.SearchIndexHistoryManager.Get(site.Id, Page.URN, page.Id);
            if (historyItem == null || historyItem.LastIndexedDate < PageModifiedDate(page))
            {
              Logger.LogTrace("Building meta-data for page '{pageId}' [{pageName}]", page.Id, page.Name);
              // we have to .Get the site and page because the .List methods don't return fully-populated page objects
              ContentMetaData metaData = await BuildContentMetaData(site, apiKey, await this.PageManager.Get(page.Id));

              if (metaData != null)
              {
                yield return metaData;
              }
            }
            else
            {
              Logger.LogTrace("Skipped page '{pageId}' [{pageName}] because it has not been changed since the last time it was indexed.", page.Id, page.Name);
            }
          }
          else
          {
            Logger.LogInformation("Skipped page '{pageId}' [{pageName}] because it is not visible to all users, and 'Index Public Pages Only' is set.", page.Id, page.Name);
          }
        }
      }
    }
  }

  /// <summary>
  /// Return the page updated date or the latest page module updated date, which 
  /// </summary>
  /// <param name="page"></param>
  /// <returns></returns>
  private DateTime PageModifiedDate(Page page)
  {
    DateTime? modifiedDate = page.DateChanged ?? page.DateAdded;

    PageModule lastChangedModule = page.Modules.OrderBy(module => module.DateChanged ?? module.DateAdded).FirstOrDefault();

    if (modifiedDate == null || (lastChangedModule != null && modifiedDate < (lastChangedModule.DateChanged ?? lastChangedModule.DateAdded)))
    {
      modifiedDate = lastChangedModule.DateChanged ?? lastChangedModule.DateAdded;
    }

    return modifiedDate ?? DateTime.MaxValue;
  }

  private async Task<ContentMetaData> BuildContentMetaData(Site site, ApiKey apiKey, Page page)
  {
    System.IO.MemoryStream htmlContent = new();
    string pageRelativeUrl = PageLink(page);

    site.SiteSettings.TryGetValue(Site.SiteSearchSettingsKeys.INDEX_PAGES_USE_SSL, out Boolean useSsl);

    if (!String.IsNullOrEmpty(pageRelativeUrl))
    {
      Uri pageUri = new(new Uri((useSsl ? "https" : "http") + Uri.SchemeDelimiter + site.DefaultSiteAlias.Alias), pageRelativeUrl);

      ContentMetaData contentItem = new()
      {
        Site = site,
        Title = !string.IsNullOrEmpty(page.Title) ? page.Title : page.Name,
        Summary = page.Description,
        Url = pageRelativeUrl,
        PublishedDate = page.DateChanged.HasValue ? page.DateChanged : page.DateAdded,
        SourceId = page.Id,
        Scope = Page.URN,
        Type = "Page",
        Keywords = page.Keywords?.Split(',').ToList(),
        Roles = await GetViewRoles(page)
      };

      if (page.LinkType == Page.LinkTypes.File && page.LinkFileId.HasValue)
      {
        // for pages with link type=File, download the file directly from the file system. This prevents some error cases, like when
        // the file is cloud-hosted with a different domain than the site, which causes the HttpClient to throw a certificate validation
        // error when it follows the redirect to the cloud-hosted file. This also allows us to set the correct content type for the file.        
        Nucleus.Abstractions.Models.FileSystem.File file = await this.FileSystemManager.GetFile(site, page.LinkFileId.Value);

        if (file != null)
        {
          using (System.IO.Stream responseStream = await this.FileSystemManager.GetFileContents(site, file))
          {
            contentItem.Content = new byte[responseStream.Length];
            await responseStream.ReadExactlyAsync(contentItem.Content.AsMemory(0, contentItem.Content.Length));
            responseStream.Close();
          }

          if (!this.ExtensionProvider.TryGetContentType(file.Path, out string mimeType))
          {
            mimeType = "application/octet-stream";
          }

          contentItem.ContentType = mimeType;
        }
      }
      else
      {
        System.Net.Http.HttpRequestMessage request = new(HttpMethod.Get, pageUri);
        if (apiKey != null)
        {
          request.Headers.Host = site.DefaultSiteAlias.Alias;
          request.Headers.UserAgent.Add(new System.Net.Http.Headers.ProductInfoHeaderValue("Nucleus-Search-Feeder", this.GetType().Assembly.GetName().Version.ToString()));
          request.Sign(apiKey.Id, apiKey.Secret);
        }

        // Signal Nucleus to only render module content
        request.Headers.Add("X-Nucleus-OverrideLayout", "ContentOnly");

        try
        {
          System.Net.Http.HttpResponseMessage response = this.HttpClient.Send(request);

          if (!response.IsSuccessStatusCode)
          {
            // response was an error, use page meta-data only
            Logger.LogWarning("Could not download page content for page id '{pageid}' using url '[{url}]'.  Status code: [{statusCode}].", page?.Id, request.RequestUri, response.StatusCode);
          }
          else
          {
            using (System.IO.Stream responseStream = await response.Content.ReadAsStreamAsync())
            {
              // Kestrel doesn't return a content-length, so we have to read into a memory stream first in order to determine the 
              // size of the content array.
              await responseStream.CopyToAsync(htmlContent);
              responseStream.Close();
            }

            contentItem.ContentType = "text/html";

            contentItem.Size = htmlContent.Length;

            htmlContent.Position = 0;
            contentItem.Content = htmlContent.ToArray();
            htmlContent.Close();
          }
        }
        catch (Exception ex)
        {
          Logger.LogError(ex, "Error downloading page content for page id '{pageid}' using url '[{url}]'.", page?.Id, request.RequestUri);
        }
      }

      return contentItem;
    }
    else
    {
      Logger.LogWarning("Could not build page meta-data for page id '{pageid}' because the page has no routes.", page?.Id);
      return null;
    }
  }

  private async Task<List<Role>> GetViewRoles(Page page)
  {
    return
      (await this.PageManager.ListPermissions(page))
        .Where(permission => permission.IsAccessAllowed() && permission.IsPageViewPermission())
        .Select(permission => permission.Role).ToList();
  }

  private static string PageLink(Page page)
  {
    if (page == null || page.Disabled || page.DefaultPageRoute() == null) return "";
    string path;

    switch (page.LinkType)
    {
      case Page.LinkTypes.Url:
        path = page.LinkUrl;
        break;

      default:
        path = page.DefaultPageRoute().Path;
        break;
    }

    // We append a "/" so that if the path contains dots the net core static file provider doesn't interpret the path as a file
    return path + (path.EndsWith('/') ? "" : "/");
  }
}
