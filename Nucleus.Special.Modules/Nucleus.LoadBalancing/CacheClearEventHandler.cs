using System.Threading.Tasks;
using Nucleus.Abstractions.EventHandlers;
using Nucleus.Abstractions.Models.Cache;

namespace Nucleus.LoadBalancing;

public class CacheClearEventHandler : ISingletonSystemEventHandler<CacheClearEventArgs, Nucleus.Abstractions.Models.Cache.CacheEventTypes.CacheClear>
{
  private CacheUpdateBroadcaster CacheUpdateBroadcaster { get; }

  public CacheClearEventHandler(CacheUpdateBroadcaster cacheUpdateBroadcaster)
  {
    this.CacheUpdateBroadcaster = cacheUpdateBroadcaster;
  }

  public async Task Invoke(CacheClearEventArgs item)
  {
    await this.CacheUpdateBroadcaster.Send(item);    
  }
}
