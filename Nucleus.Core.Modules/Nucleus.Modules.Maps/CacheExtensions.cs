using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models.Cache;
using Nucleus.Modules.Maps.Models;

namespace Nucleus.Modules.Maps
{
	public static	class CacheExtensions
	{		
    public static CacheCollection<Guid, IEnumerable<MapMarker>> ModuleMapMarkersCache(this ICacheManager cacheManager)
    {
      return cacheManager.Get<Guid, IEnumerable<MapMarker>>();
    }
  }
}
