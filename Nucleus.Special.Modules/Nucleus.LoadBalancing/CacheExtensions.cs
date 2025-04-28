using System.Collections.Generic;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models.Cache;
using Nucleus.LoadBalancing.Models;

namespace Nucleus.LoadBalancing;

/// <summary>
/// Cache Collection extension used to manage the cache for the servers list. 
/// </summary>
public static class CacheExtensions
{
  public const string CACHE_KEY = "load-balancing-servers";

  public static CacheCollection<string, List<Server>> ServersCache(this ICacheManager cacheManager)
  {
    return cacheManager.Get<string, List<Server>>();
  }
}
