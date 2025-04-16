using System;
using Nucleus.Abstractions.Models;
using Microsoft.Extensions.Logging;
using Nucleus.Extensions.Logging;
using System.Collections.Generic;
using System.Linq;
using System.Data;
using Nucleus.Abstractions.EventHandlers;
using Nucleus.Abstractions.EventHandlers.SystemEventTypes;
using Nucleus.LoadBalancing.Models;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace Nucleus.LoadBalancing.DataProviders;

/// <summary>
/// Map Servers module data provider.
/// </summary>
/// <remarks>
/// This class implements the IDocumentsDataProvider interface, and inherits the base Nucleus entity framework data provider class.
/// </remarks>
public class LoadBalancingDataProvider : Nucleus.Data.EntityFramework.DataProvider, ILoadBalancingDataProvider
{
  protected IEventDispatcher EventManager { get; }
  protected new LoadBalancingDbContext Context { get; }

  public LoadBalancingDataProvider(LoadBalancingDbContext context, IEventDispatcher eventManager, ILogger<LoadBalancingDataProvider> logger) : base(context, logger)
  {
    this.EventManager = eventManager;
    this.Context = context;
  }

  public async Task<List<Server>> ListServers()
  {
    return await this.Context.Servers
      .Include(server => server.ApiKey)
      .AsNoTracking()
      .AsSingleQuery()
      .ToListAsync();
  }

  public async Task SaveServer(Server server)
  {
    Action raiseEvent;

    Boolean isNew = !await this.Context.Servers.Where(existing => existing.Id == server.Id).AnyAsync();

    this.Context.Attach(server);

    if (isNew)
    {
      this.Context.Entry(server).State = EntityState.Added;
      raiseEvent = new(() => { this.EventManager.RaiseEvent<Server, Create>(server); });
    }
    else
    {
      this.Context.Entry(server).State = EntityState.Modified;
      raiseEvent = new(() => { this.EventManager.RaiseEvent<Server, Update>(server); });
    }

    await this.Context.SaveChangesAsync<Server>();

    raiseEvent.Invoke();
  }

  public async Task DeleteServer(Server server)
  {
    this.Context.Remove(server);
    await this.Context.SaveChangesAsync<Server>();
  }


}