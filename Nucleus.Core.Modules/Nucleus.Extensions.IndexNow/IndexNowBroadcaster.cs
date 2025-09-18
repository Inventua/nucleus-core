using System;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions;
using Nucleus.Extensions;
using Nucleus.Abstractions.Models;
using Nucleus.ViewFeatures;
using Nucleus.Abstractions.Managers;
using Nucleus.Extensions.IndexNow.Models;
using System.Collections.Concurrent;
using System.Threading;
using System.Collections.Generic;

namespace Nucleus.Extensions.IndexNow;

/// <summary>
/// The IndexNowBroadcaster sends updates to an IndexNow service.
/// </remarks>
public class IndexNowBroadcaster
{
  private readonly TimeSpan REQUEST_TIMEOUT = TimeSpan.FromSeconds(20);

  private ISiteManager SiteManager { get; }

  private IPageManager PageManager { get; }

  private IPageModuleManager PageModuleManager { get; }

  private IRestApiClient ApiClient { get; }

  private ILogger Logger { get; }

  private ConcurrentDictionary<Guid, IndexNowNotification> Queue { get; } = new();
  //private static readonly System.Threading.Lock queueLockObject = new();

  private Timer Timer { get; set; }

  private const int RETRY_COUNT = 3;

  public IndexNowBroadcaster(ISiteManager siteManager, IPageManager pageManager, IPageModuleManager pageModuleManager, IRestApiClient apiClient, ILogger<IndexNowBroadcaster> logger)
  {
    this.SiteManager = siteManager;
    this.PageManager = pageManager;
    this.PageModuleManager = pageModuleManager;
    this.ApiClient = apiClient;
    this.Logger = logger;

    this.Timer = new(DoWork, null, TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(60));
  }

  public async Task Send(Page page)
  {
    Site site = await this.SiteManager.Get(page.SiteId);

    try
    {
      IndexNowNotification notification = BuildNotification(site, page);
      if (notification != null)
      {
        QueueNotification(notification);
      }
    }
    catch (Exception ex)
    {
      Logger.LogError(ex, "Sending notification for site '{siteId}/{siteName}', 'page {pageId}/{pageName}'.", site.Id, site.Name, page.Id, page.Name);
    }
  }

  public async Task Send(PageModule module)
  {
    Page page = await this.PageManager.Get(module.PageId);
    if (page == null) return;

    Site site = await this.SiteManager.Get(page.SiteId);
    if (site == null) return;

    try
    {
      IndexNowNotification notification = BuildNotification(site, page);
      if (notification != null)
      {
        QueueNotification(notification);
      }
    }
    catch (Exception ex)
    {
      Logger.LogError(ex, "Sending notification for site '{siteId}/{siteName}', page '{pageId}/{pageName}', module '{moduleId}/{title}'.", site.Id, site.Name, page.Id, page.Name, module.Id, module.Title);
    }
  }

  public async Task Send(Content content)
  {
    PageModule module = await this.PageModuleManager.Get(content.PageModuleId);
    Page page = await this.PageManager.Get(module.PageId);
    Site site = await this.SiteManager.Get(page.SiteId);
    
    try
    {
      IndexNowNotification notification = BuildNotification(site, page);

      if (notification != null)
      {
        QueueNotification(notification);
      }
    }
    catch (Exception ex)
    {
      Logger.LogError(ex, "Sending notification for site '{siteId}/{siteName}', 'page {pageId}/{pageName}, module '{moduleId}/{title}'.", site.Id, site.Name, page.Id, page.Name, module.Id, module.Title);
    }
  }

  private IndexNowNotification BuildNotification(Site site, Page page)
  {
    Models.Settings settings = new();
    settings.GetSettings(site);

    if (String.IsNullOrEmpty(settings.ServiceUrl) && String.IsNullOrEmpty(settings.ApiKey))
    {
      // IndexNow is not configured for this site, so we do nothing (not an error condition)
      return null;
    }

    // validate service Url    
    if (String.IsNullOrEmpty(settings.ServiceUrl))
    {
      throw new InvalidOperationException("Service Url is not set.");
    }

    // validate key    
    if (String.IsNullOrEmpty(settings.ApiKey))
    {
      throw new InvalidOperationException("Api key is not set.");
    }

    return new()
    {
      ServiceUrl = settings.ServiceUrl,
      PageId = page.Id,
      Host = site.AbsoluteUrl(settings.UseSsl),
      Key = settings.ApiKey,
      KeyLocation = site.AbsoluteUrl($"indexnow-key-{settings.ApiKey}.txt", settings.UseSsl),
      Urls = page.Routes.Select(route => site.AbsoluteUri(route.Path, settings.UseSsl).ToString()).ToList()
    };
  }

  private void QueueNotification(IndexNowNotification notification)
  {
    // this adds or updates an item
    this.Queue[notification.PageId] = notification;
  }

  private void DoWork(object state)
  {
    if (this.Queue.Count > 0)
    {
      List<Task> tasks = [];

      try
      {
        foreach (IndexNowNotification notification in this.Queue.Values)
        {
          tasks.Add(Task.Run(async () =>
          {
            try
            {
              if (await SendNotification(notification))
              {
                if (!this.Queue.TryRemove(notification.PageId, out _))
                {
                  // this should not happen, but we log it for troubleshooting in case it does
                  Logger.LogWarning("Failed to remove queued notification for page [{pageid}] after it was successfully sent.", notification.PageId);
                }
              }
              else
              {
                notification.Retries++;
              }
            }
            catch (Exception ex)
            {
              Logger.LogError(ex, "Sending notification for page [{pageId}].", notification.PageId);
              notification.Retries++;
            }

            if (notification.Retries >= RETRY_COUNT)
            {
              if (!this.Queue.TryRemove(notification.PageId, out _))
              {
                // this should not happen, but we log it for troubleshooting in case it does
                Logger.LogWarning("Failed to remove queued notification for page [{pageid}] after its retry count expired.", notification.PageId);
              }
            }
          }));

        }
      }
      catch (Exception e)
      {
        Logger.LogError(e, "Processing notifications queue.");
      }

      Task.WaitAll(tasks);
    }
  }

  private Task<Boolean> SendNotification(IndexNowNotification notification)
  {
    // validate url 
    if (String.IsNullOrEmpty(notification.ServiceUrl))
    {
      throw new ArgumentException("Service Url may not be empty or null.", nameof(notification.ServiceUrl));
    }

    System.Threading.CancellationTokenSource cancellationTokenSource = new(REQUEST_TIMEOUT);

    return Task.Run(async Task<Boolean> () =>
    {
      try
      {
        HttpResponseMessage response = await this.ApiClient.GetResponse
        (
          notification.ServiceUrl,
          string.Empty,
          System.Net.Http.HttpMethod.Post,
          string.Empty,
          notification,
          cancellationTokenSource.Token
        );

        if (!response.IsSuccessStatusCode)
        {
          this.Logger.LogError("An error response ({status}) was received when sending an IndexNow notification to server '{serviceurl}' [{url}]. {message}", response.StatusCode, notification.ServiceUrl, String.Join(',', notification.Urls), response.Content.ReadAsStringAsync());
          return false;
        }
        else
        {
          this.Logger.LogDebug("Successfully sent an IndexNow notification to server '{serviceurl}' [{url}].", notification.ServiceUrl, String.Join(',', notification.Urls));
          return true;
        }
      }
      catch (Exception ex)
      {
        this.Logger.LogError(ex, "Error sending an IndexNow notification to server '{serverName}' [{item}].", notification.ServiceUrl, String.Join(',', notification.Urls));
        return false;
      }
    });
  }
}
