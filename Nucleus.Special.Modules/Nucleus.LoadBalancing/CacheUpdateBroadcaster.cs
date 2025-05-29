using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Models.Cache;
using Nucleus.Extensions;
using Nucleus.LoadBalancing.Models;

namespace Nucleus.LoadBalancing;

/// <summary>
/// The CacheUpdateBroadcaster is responsible for sending cache clear and cache item remove instructions to configured servers in a 
/// load-balanced environment. The purpose of cache instructions is to have other servers in the load blanaced environment remove stale 
/// data from their cache, so that edited data is re-read from the database. Instruction messages are received and processed by the 
/// <seealso cref="Controllers.CacheController"/> running on other servers.
/// </summary>
/// <remarks>
/// Signing: 
/// Requests are signed using the Api Key that is selected for the server. The <seealso cref="Controllers.CacheController"/> validates 
/// request signatures and will return Forbidden() if any request signature is not valid.
/// 
/// Error handling: 
/// Errors and "non-success" HTTP responses are logged.
/// 
/// "Self" detection: 
/// The message instructions include an auto-generated identity (guid) for the originating server. This value is generated 
/// during startup. <seealso cref="Controllers.CacheController"/> returns a HTTP 422 response if the receiving server has the same identity \
/// as the sending server, and we populate the <see cref="SameIdentityNodes"/> list so that we don't continue to send instructions to "ourself".
/// </remarks>
public class CacheUpdateBroadcaster
{
  private const string CACHE_MANAGER_ENDPOINT = "/api/loadbalancing/cache";
  
  private const string CACHE_CLEARED_NOTIFICATION_ACTION = nameof(Controllers.CacheController.ClearCache);
  private const string CACHE_ITEM_REMOVED_NOTIFICATION_ACTION = nameof(Controllers.CacheController.RemoveCacheItem);
  private const string VERIFY_ACTION = nameof(Controllers.CacheController.Verify);

  private readonly TimeSpan INIT_TIMEOUT = TimeSpan.FromSeconds(30);
  private readonly TimeSpan REQUEST_TIMEOUT = TimeSpan.FromSeconds(20);

  private IRestApiClient ApiClient { get; }

  private LoadBalancingManager LoadBalancingManager { get; }
  private ILogger Logger { get; }

  private List<Models.Server> SameIdentityNodes { get; } = [];

  private System.Threading.Lock SameIdentityListLock { get; } = new();

  public CacheUpdateBroadcaster(IRestApiClient apiClient, LoadBalancingManager loadBalancingManager, ILogger<CacheUpdateBroadcaster> logger)
  {
    this.ApiClient = apiClient;
    this.LoadBalancingManager = loadBalancingManager;
    this.Logger = logger;
  }

  public async Task<HttpResponseMessage> Verify(Models.Server server)
  {
    HttpResponseMessage response = await this.ApiClient.GetResponse
    (
      server.Name,
      CACHE_MANAGER_ENDPOINT,
      System.Net.Http.HttpMethod.Post,
      VERIFY_ACTION,
      request => request.Sign(server.ApiKey.Id, server.ApiKey.Secret),
      new CacheClearMessage(this.LoadBalancingManager.Identity, ""),
      CancellationToken.None
    );

    return response;
  }

  public async Task Send(CacheClearEventArgs item)
  {
    await Send(CACHE_CLEARED_NOTIFICATION_ACTION, new Models.CacheClearMessage(this.LoadBalancingManager.Identity, item.CacheName));
  }

  public async Task Send(CacheItemRemoveEventArgs item)
  {
    await Send(CACHE_ITEM_REMOVED_NOTIFICATION_ACTION, new Models.CacheItemRemoveMessage(this.LoadBalancingManager.Identity, item.CacheName, item.Key, item.ItemType));
  }

  private async Task Send(string action, object item)
  {
    List<Task> tasks = [];
    System.Threading.CancellationTokenSource cancellationTokenSource = new(REQUEST_TIMEOUT);

    List<Models.Server> servers = await this.LoadBalancingManager.ListServers();

    foreach (Server server in servers.Where(server => server.Enabled && !SameIdentityNodes.Contains(server)))
    {
      tasks.Add
      (
        Task.Run(async () =>
        {
          try
          {
           HttpResponseMessage response = await this.ApiClient.GetResponse
            (
              server.Name,
              CACHE_MANAGER_ENDPOINT,
              System.Net.Http.HttpMethod.Post,
              action,
              request => request.Sign(server.ApiKey.Id, server.ApiKey.Secret),
              item, 
              cancellationTokenSource.Token
            );

            if (response.StatusCode == System.Net.HttpStatusCode.UnprocessableEntity)
            {
              // the service has sent a message to itself. Store in SameIdentityNodes so we can stop doing that.
              using (this.SameIdentityListLock.EnterScope())
              {
                if (!this.SameIdentityNodes.Any(existing => existing.Id == server.Id))
                {
                  this.SameIdentityNodes.Add(server);
                }
              }
            }
            else if (!response.IsSuccessStatusCode)
            {
              this.Logger.LogError("An error response ({status}) was received when broadcasting a '{action}' action to server '{serverName}' [{item}].", response.StatusCode, action, server.Name, item);
            }
          }
          catch (Exception ex)
          {
            this.Logger.LogError(ex, "Error broadcasting a '{action}' action to server '{serverName}' [{item}].", action, server.Name, item);
          }
        })
      );
    }

    try
    {
      Task.WaitAll(tasks, cancellationTokenSource.Token);
    }
    catch (Exception ex)
    {
      this.Logger.LogError(ex, "Error broadcasting {action}/{item}", action, item);
    }
  }
}
