using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Linq;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions.EventHandlers;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models.Cache;
using Nucleus.Abstractions.Models.Configuration;

namespace Nucleus.Core.Managers;

public class CacheManager : ICacheManager
{
  private Dictionary<string, ICacheCollection> Caches { get; } = [];
  private IConfiguration Configuration { get; }
  private ILogger<ICacheManager> Logger { get; }
  protected IEventDispatcher EventManager { get; }

  private Meter CacheMeter { get; }

  private static readonly System.Threading.Lock lockObject = new();

  public CacheManager(IMeterFactory meterFactory, IConfiguration configuration, IEventDispatcher eventManager, ILogger<ICacheManager> logger)
  {
    this.Configuration = configuration;
    this.EventManager = eventManager;
    this.Logger = logger;

    this.CacheMeter = meterFactory.Create("nucleus.cache", typeof(CacheManager).Assembly.GetName().Version.ToString());
    this.CacheMeter.CreateObservableGauge("nucleus.cache", GetCacheCounts, description: "Nucleus cache counters.");
  }

  private IEnumerable<Measurement<int>> GetCacheCounts()
  {
    foreach (KeyValuePair<string, ICacheCollection> cache in this.Caches)
    {
      yield return new Measurement<int>(cache.Value.Count, new List<KeyValuePair<string, object>>()
      {
        new("cache_name", cache.Value.Name.ToLower()),
        new("capacity", cache.Value.Options.Capacity),
        new("expiry_time_seconds", cache.Value.Options.ExpiryTime.TotalSeconds)
      });
    }
  }

  private static string CacheKey<TKey, TModel>(string caller)
  {
    return $"{caller} {typeof(TKey).FullName} {typeof(TModel).FullName}";
  }

  private CacheCollection<TKey, TModel> Add<TKey, TModel>(string cacheName)
  {
    string cacheKey = CacheKey<TKey, TModel>(cacheName);

    if (!this.Caches.TryGetValue(cacheKey, out ICacheCollection cache))
    {
      using (lockObject.EnterScope())
      {
        if (!this.Caches.TryGetValue(cacheKey, out cache))
        {
          CacheOption options = new();
          this.Configuration.GetSection($"{CacheOption.Section}:{cacheName}").Bind(options, binderOptions => binderOptions.BindNonPublicProperties = true);

          this.Logger?.LogDebug("Creating cache:'{configItemName}' with capacity={capacity}, expiry time={expiry}.", cacheName, options.Capacity, options.ExpiryTime);

          CacheCollection<TKey, TModel> newCache = new(cacheName, this.Logger, options);
          this.Caches.Add(cacheKey, newCache);

          newCache.CacheCleared += HandleCacheCleared;
          newCache.CacheItemRemoved += HandleCacheItemRemoved;

          return newCache;
        }
      }
    }

    return cache as CacheCollection<TKey, TModel>;
  }

  /// <inheritDoc />
  public CacheCollection<TKey, TModel> Get<TKey, TModel>([System.Runtime.CompilerServices.CallerMemberName] string cacheName = "Default")
  {
    if (this.Caches.TryGetValue(CacheKey<TKey, TModel>(cacheName), out ICacheCollection cache))
    {
      CacheCollection<TKey, TModel> result = cache as CacheCollection<TKey, TModel>;

      if (result != null)
      {
        return result;
      }
    }

    return Add<TKey, TModel>(cacheName);
  }

  /// <inheritDoc />
  public ICacheCollection GetByName(string cacheName)
  {
    using (lockObject.EnterScope())
    {
      return this.Caches.Values.Where(cache => cache.Name == cacheName).FirstOrDefault();
    }
  }

  /// <inheritDoc />
  public IEnumerable<CacheReport> Report()
  {
    // we use locking for Report() so that cache activity during reporting does not cause errors.
    using (lockObject.EnterScope())
    {
      return this.Caches.Values
      .Select(cache => new CacheReport() { Name = cache.Name, Count = cache.Count, Options = cache.Options });
    }
  }

  /// <inheritDoc />
  public void Collect()
  {
    using (lockObject.EnterScope())
    {
      foreach (ICacheCollection cache in this.Caches.Values)
      {
        cache.Collect();
      }
    }
  }

  /// <inheritDoc />
  public void ClearAll()
  {
    using (lockObject.EnterScope())
    {
      foreach (ICacheCollection cache in this.Caches.Values)
      {
        cache.Clear();
      }
    }
  }

  /// <summary>
  /// Raise a system event so that subscribers can catch and handle "cache cleared" events.
  /// </summary>
  /// <param name="sender"></param>
  /// <param name="e"></param>
  /// <remarks>
  /// The Load balancing cache management component uses the system event to propagate cache changes to other servers.
  /// </remarks>
  private void HandleCacheCleared(object sender, CacheClearedEventArgs e)
  {
    this.EventManager.RaiseEvent<CacheClearedEventArgs, Nucleus.Abstractions.Models.Cache.CacheEventTypes.CacheCleared>(e);
  }

  /// <summary>
  /// Raise a system event so that subscribers can catch and handle "cache item removed" events.
  /// </summary>
  /// <param name="sender"></param>
  /// <param name="e"></param>
  /// <remarks>
  /// Manager classes (which use caching) remove items from the cache when the user updates their content.
  /// The Load balancing cache management component uses the system event to propagate cache changes to other servers.
  /// </remarks>
  private void HandleCacheItemRemoved(object sender, CacheItemRemovedEventArgs e)
  {
    this.EventManager.RaiseEvent<CacheItemRemovedEventArgs, Nucleus.Abstractions.Models.Cache.CacheEventTypes.CacheItemRemoved>(e);
  }
}
