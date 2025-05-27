using System.Threading.Tasks;
using Nucleus.Abstractions.EventHandlers;
using Nucleus.Abstractions.Models.Cache;

namespace Nucleus.LoadBalancing;

/// <summary>
/// Class which listens for CacheItemRemove system events and calls the CacheUpdateBroadcaster to propagate them to other servers.
/// </summary>
public class CacheItemRemoveEventHandler : ISingletonSystemEventHandler<CacheItemRemoveEventArgs, Nucleus.Abstractions.Models.Cache.CacheEventTypes.CacheItemRemove>
{ 
  private CacheUpdateBroadcaster CacheUpdateBroadcaster { get; }

  public CacheItemRemoveEventHandler(CacheUpdateBroadcaster cacheUpdateBroadcaster)
  {
    this.CacheUpdateBroadcaster = cacheUpdateBroadcaster;
  }

  public async Task Invoke(CacheItemRemoveEventArgs item)
  {
    await this.CacheUpdateBroadcaster.Send(item);
  }
}
