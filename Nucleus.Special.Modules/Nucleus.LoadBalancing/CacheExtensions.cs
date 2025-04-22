using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models.Cache;
using Nucleus.LoadBalancing.Models;

namespace Nucleus.LoadBalancing
{
	public static	class CacheExtensions
	{
    public const string CACHE_KEY = "load-balancing-servers";

    public static CacheCollection<string, List<Server>> ServersCache(this ICacheManager cacheManager)
    {
      return cacheManager.Get<string, List<Server>>();
    }
  }
}
