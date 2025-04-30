using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Cache;
using Nucleus.Extensions;
using Nucleus.LoadBalancing.Models;

namespace Nucleus.LoadBalancing.Controllers;

/// <summary>
/// Web service (API) which receives cache update notifications fromn other servers and invalidates the affected cache entries to trigger reload
/// of data from the database.
/// </summary>
[ApiController]
[Route("/api/[extension]/[controller]")]
[IgnoreAntiforgeryToken]
[Extension("LoadBalancing")]
public class CacheController : ControllerBase
{
  private ICacheManager CacheManager { get; }
  private IApiKeyManager ApiKeyManager { get; }
  private LoadBalancingManager LoadBalancingManager { get; }

  private ILogger Logger { get; }

  public CacheController(LoadBalancingManager loadBalancingManager, ICacheManager cacheManager, IApiKeyManager apiKeyManager, ILogger<CacheController> logger)
  {
    this.LoadBalancingManager = loadBalancingManager;
    this.CacheManager = cacheManager;
    this.ApiKeyManager = apiKeyManager;
    this.Logger = logger;
  }

  /// <summary>
  /// Return an OK response with no data.
  /// </summary>
  /// <returns></returns>
  /// <remarks>
  /// This action can be used as a basic test that the service is accessible.
  /// </remarks>
  [HttpGet]
  public ActionResult Index()
  {
    return Ok();
  }

  /// <summary>
  /// Validate the supplied request signature.
  /// </summary>
  /// <param name="item"></param>
  /// <returns></returns>
  /// <remarks>
  /// This action is used by the <see cref="SettingsController.TestServer(ViewModels.Settings, Guid)"/> action to test a connection to a node. 
  /// </remarks>
  [HttpPost]
  [ProducesResponseType(StatusCodes.Status200OK)]
  [ProducesResponseType(StatusCodes.Status400BadRequest)]
  [ProducesResponseType(StatusCodes.Status403Forbidden)]
  [ProducesResponseType(StatusCodes.Status409Conflict)]
  [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
  [Route(nameof(Verify))]
  public async Task<ActionResult> Verify(CacheClearMessage item)
  {
    if (Request.IsSigned(out Guid accessKey))
    {
      ApiKey key = await this.ApiKeyManager.Get(accessKey);
      if (key != null)
      {
        if (!key.Scope.Split([';']).Contains("load-balancing"))
        {
          this.Logger.LogCritical("Load balancing cache controller was called with an invalid access key - scope does not contain 'load-balancing' ('Invalid access key: {key}')", accessKey);
          // This is a special response for the Verify() function, so that we can show the validation cause. Other actions which validate the request signature
          // should just log and return Forbid().
          return Conflict();
        }
        else
        {
          if (Request.IsValid(key.Secret, out string reason))
          {
            if (item.Identity == this.LoadBalancingManager.Identity)
            {
              // return HTTP 422 to signal that the server has sent a request to itself. The CacheUpdateBroadcaster handles this response by 
              // storing a list of servers that are "me", and not sending them any more requests.
              return UnprocessableEntity();
            }
            else
            {
              return Ok();
            }
          }
          else
          {
            this.Logger.LogCritical("Load balancing cache controller was called with an invalid signature ('{reason}')", reason);
          }
        }
      }
      else
      {
        this.Logger.LogCritical("Load balancing cache controller was called with an invalid signature ('Invalid access key: {key}')", accessKey);
      }
    }

    return Forbid();
  }

  /// <summary>
  /// Clear the specified cache.
  /// </summary>
  /// <param name="item"></param>
  /// <returns></returns>
  [HttpPost]
  [ProducesResponseType(StatusCodes.Status200OK)]
  [ProducesResponseType(StatusCodes.Status400BadRequest)]
  [ProducesResponseType(StatusCodes.Status403Forbidden)]
  [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
  [Route(nameof(ClearCache))]
  public async Task<ActionResult> ClearCache(CacheClearMessage item)
  {
    if (Request.IsSigned(out Guid accessKey))
    {
      ApiKey key = await this.ApiKeyManager.Get(accessKey);
      if (key != null)
      {
        if (!key.Scope.Split([';']).Contains("load-balancing"))
        {
          this.Logger.LogCritical("Load balancing cache controller was called with an invalid access key - scope does not contain 'load-balancing' ('Invalid access key: {key}')", accessKey);
        }
        else
        {
          if (Request.IsValid(key.Secret, out string reason))
          {
            if (item.Identity == this.LoadBalancingManager.Identity)
            {
              // return HTTP 422 to signal that the server has sent a request to itself. The CacheUpdateBroadcaster handles this response by 
              // storing a list of servers that are "me", and not sending them any more requests.
              return UnprocessableEntity();
            }
            else
            {
              (this.CacheManager.GetByName(item.CacheName) as ILowLevelCacheCollection)
                ?.Truncate();
              return Ok();
            }
          }
          else
          {
            this.Logger.LogCritical("Load balancing cache controller was called with an invalid signature ('{reason}')", reason);
          }
        }
      }
      else
      {
        this.Logger.LogCritical("Load balancing cache controller was called with an invalid signature ('Invalid access key: {key}')", accessKey);
      }
    }

    return Forbid();
  }

  /// <summary>
  /// Remove the specified item from the specified cache.
  /// </summary>
  /// <param name="item"></param>
  /// <returns></returns>
  [HttpPost]
  [ProducesResponseType(StatusCodes.Status200OK)]
  [ProducesResponseType(StatusCodes.Status400BadRequest)]
  [ProducesResponseType(StatusCodes.Status403Forbidden)]
  [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
  [Route(nameof(RemoveCacheItem))]
  public async Task<ActionResult> RemoveCacheItem(CacheItemRemoveMessage item)
  {
    if (Request.IsSigned(out Guid accessKey))
    {
      ApiKey key = await this.ApiKeyManager.Get(accessKey);
      if (key != null)
      {
        if (!key.Scope.Split([';']).Contains("load-balancing"))
        {
          this.Logger.LogCritical("Load balancing cache controller was called with an invalid access key - scope does not contain 'load-balancing' ('Invalid access key: {key}')", accessKey);
        }
        else
        {
          if (Request.IsValid(key.Secret, out string reason))
          {
            if (item.Identity == this.LoadBalancingManager.Identity)
            {
              // return HTTP 422 to signal that the server has sent a request to itself. The CacheUpdateBroadcaster handles this response by 
              // storing a list of servers that are "me", and not sending them any more requests.
              return UnprocessableEntity();
            }
            else
            {
              (this.CacheManager.GetByName(item.CacheName) as ILowLevelCacheCollection)
                ?.RemoveItem(item.Key);
              return Ok();
            }
          }
          else
          {
            this.Logger.LogCritical("Load balancing cache controller was called with an invalid signature ('{reason}')", reason);
            return Forbid();
          }
        }
      }
      else
      {
        this.Logger.LogCritical("Load balancing cache controller was called with an invalid signature ('Invalid access key: {key}')", accessKey);
        return Forbid();
      }
    }

    return Forbid();
  }
}