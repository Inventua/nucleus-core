using System.Threading.Tasks;
using Nucleus.Abstractions.EventHandlers;
using Nucleus.Abstractions.Models;

namespace Nucleus.Extensions.IndexNow;

/// <summary>
/// Class which listens for Page create, update and delete system events and calls the IndexNowBroadcaster to inform search indexes of the change.
/// </summary>
public class PageModuleEventHandler : 
  ISingletonSystemEventHandler<Nucleus.Abstractions.Models.PageModule, Nucleus.Abstractions.EventHandlers.SystemEventTypes.Create>,
  ISingletonSystemEventHandler<Nucleus.Abstractions.Models.PageModule, Nucleus.Abstractions.EventHandlers.SystemEventTypes.Update>,
  ISingletonSystemEventHandler<Nucleus.Abstractions.Models.PageModule, Nucleus.Abstractions.EventHandlers.SystemEventTypes.Delete>
{ 
  private IndexNowBroadcaster IndexNowBroadcaster { get; }

  public PageModuleEventHandler(IndexNowBroadcaster updateBroadcaster)
  {
    this.IndexNowBroadcaster = updateBroadcaster;
  }

  public async Task Invoke(PageModule module)
  {
    await this.IndexNowBroadcaster.Send(module);

  }
}
