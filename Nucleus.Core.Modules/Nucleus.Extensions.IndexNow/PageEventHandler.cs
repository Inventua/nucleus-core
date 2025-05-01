using System.Threading.Tasks;
using Nucleus.Abstractions.EventHandlers;
using Nucleus.Abstractions.Models;

namespace Nucleus.Extensions.IndexNow;

/// <summary>
/// Class which listens for Page create, update and delete system events and calls the IndexNowBroadcaster to inform search indexes of the change.
/// </summary>
public class PageEventHandler : 
  ISingletonSystemEventHandler<Page, Nucleus.Abstractions.EventHandlers.SystemEventTypes.Create>,
  ISingletonSystemEventHandler<Page, Nucleus.Abstractions.EventHandlers.SystemEventTypes.Update>,
  ISingletonSystemEventHandler<Page, Nucleus.Abstractions.EventHandlers.SystemEventTypes.Delete>
{ 
  private IndexNowBroadcaster IndexNowBroadcaster { get; }

  public PageEventHandler(IndexNowBroadcaster updateBroadcaster)
  {
    this.IndexNowBroadcaster = updateBroadcaster;
  }

  public async Task Invoke(Page page)
  {
    await this.IndexNowBroadcaster.Send(page);

  }
}
