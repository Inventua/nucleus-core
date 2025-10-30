using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.EventHandlers.SystemEventTypes;
using Nucleus.Abstractions.Managers;

namespace Nucleus.Modules.Forums.EventHandlers;

public class RoleUpdateEventHandler : Nucleus.Abstractions.EventHandlers.ISingletonSystemEventHandler<Role, Update>
{
  private ICacheManager CacheManager { get; }

  public RoleUpdateEventHandler(ICacheManager cacheManager)
  {
    this.CacheManager = cacheManager;
  }

  public Task Invoke(Role role)
  {
    // a role has been updated; clear forum caches so permissions are re-evaluated
    this.CacheManager.GroupsCache().Clear();
    this.CacheManager.ForumsCache().Clear();

    return Task.CompletedTask;
  }
}
