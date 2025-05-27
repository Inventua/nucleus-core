using System.Threading.Tasks;
using Nucleus.Abstractions.EventHandlers;
using Nucleus.Abstractions.Models;

namespace Nucleus.Extensions.IndexNow;

/// <summary>
/// Class which listens for Content create, update and delete system events and calls the IndexNowBroadcaster to inform search indexes of the change.
/// </summary>
public class ContentEventHandler : 
  ISingletonSystemEventHandler<Content, Nucleus.Abstractions.EventHandlers.SystemEventTypes.Create>,
  ISingletonSystemEventHandler<Content, Nucleus.Abstractions.EventHandlers.SystemEventTypes.Update>,
  ISingletonSystemEventHandler<Content, Nucleus.Abstractions.EventHandlers.SystemEventTypes.Delete>
{ 
  private IndexNowBroadcaster IndexNowBroadcaster { get; }

  public ContentEventHandler(IndexNowBroadcaster updateBroadcaster)
  {
    this.IndexNowBroadcaster = updateBroadcaster;
  }

  public async Task Invoke(Content content)
  {
    await this.IndexNowBroadcaster.Send(content);
  }
}
