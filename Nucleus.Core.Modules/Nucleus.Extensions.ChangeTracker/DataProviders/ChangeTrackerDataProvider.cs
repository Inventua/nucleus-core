using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions.EventHandlers;
using Nucleus.Abstractions.EventHandlers.SystemEventTypes;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions.ChangeTracker.Models;

namespace Nucleus.Extensions.ChangeTracker.DataProviders;
/// <summary>
/// Module data provider.
/// </summary>
/// <remarks>
/// This class implements the IChangeTrackerDataProvider interface, and inherits the base Nucleus entity framework data provider class.
/// </remarks>
public class ChangeTrackerDataProvider : Nucleus.Data.EntityFramework.DataProvider, IChangeTrackerDataProvider
{
  protected IEventDispatcher EventManager { get; }
  protected new ChangeTrackerDbContext Context { get; }

  public ChangeTrackerDataProvider(ChangeTrackerDbContext context, IEventDispatcher eventManager, ILogger<ChangeTrackerDataProvider> logger) : base(context, logger)
  {
    this.EventManager = eventManager;
    this.Context = context;
  }

  public async Task<TrackedChange> Get(Guid id)
  {
    return await this.Context.TrackedChanges
      .Where(trackedChange => trackedChange.Id == id)
      .AsNoTracking()
      .FirstOrDefaultAsync();
  }

  public async Task<List<TrackedChange>> List(Site site)
  {
    return await this.Context.TrackedChanges
      .Where(trackedChange => trackedChange.SiteId == site.Id)
      //.Include(TrackedChange => TrackedChange.ChangedBy)
      .Include(trackedChange => trackedChange.Page)
        .ThenInclude(page => page.Routes)
      .Include(trackedChange => trackedChange.Module)
        .ThenInclude(module => module.ModuleDefinition)
      .OrderByDescending(trackedChange => trackedChange.DateChanged)
      .AsNoTracking()
      .AsSingleQuery()
      .ToListAsync();
  }

  public async Task<List<TrackedChange>> List(Site site, Page page)
  {
    return await this.Context.TrackedChanges
      .Where(trackedChange => trackedChange.SiteId == site.Id && trackedChange.Page.Id == page.Id)
      //.Include(TrackedChange => TrackedChange.Author)
      .Include(trackedChange => trackedChange.Page)
        .ThenInclude(page => page.Routes)
      .Include(trackedChange => trackedChange.Module)
        .ThenInclude(module => module.ModuleDefinition)
      .OrderByDescending(trackedChange => trackedChange.DateChanged)
      .AsNoTracking()
      .AsSingleQuery()
      .ToListAsync();
  }

  public async Task<List<TrackedChange>> List(Site site, Page page, PageModule module)
  {
    return await this.Context.TrackedChanges
      .Where(trackedChange => trackedChange.SiteId == site.Id && trackedChange.Page.Id == page.Id && trackedChange.Module.Id == module.Id)
      //.Include(TrackedChange => TrackedChange.Author)
      .Include(trackedChange => trackedChange.Page)
        .ThenInclude(page => page.Routes)
      .Include(trackedChange => trackedChange.Module)
        .ThenInclude(module => module.ModuleDefinition)
      .OrderByDescending(trackedChange => trackedChange.DateChanged)
      .AsNoTracking()
      .AsSingleQuery()
      .ToListAsync();
  }

  public async Task<TrackedChange> GetLatest(Site site, string entityID, string entityType)
  {
    return await this.Context.TrackedChanges
      .Where(trackedChange => EF.Property<Guid>(trackedChange, "SiteId") == site.Id && trackedChange.EntityId == entityID && trackedChange.EntityType == entityType)
      .OrderByDescending(trackedChange => trackedChange.DateChanged)
      .AsNoTracking()
      .AsSingleQuery()
      .FirstOrDefaultAsync();
  }

  public async Task Save(TrackedChange trackedChange)
  {
    //Action raiseEvent;

    Boolean isNew = trackedChange.Id == Guid.Empty || !await this.Context.TrackedChanges
      .Where(existing => existing.Id == trackedChange.Id)
      .AsNoTracking()
      .AnyAsync();

    this.Context.Attach(trackedChange);

    if (isNew)
    {
      this.Context.Entry(trackedChange).State = EntityState.Added;
      
      // we do not raise events for TrackedChange entities
      // raiseEvent = new(() => { this.EventManager.RaiseEvent<TrackedChange, Create>(trackedChange); });
    }
    else
    {
      this.Context.Entry(trackedChange).State = EntityState.Modified;
      // we do not raise events for TrackedChange entities
      //raiseEvent = new(() => { this.EventManager.RaiseEvent<TrackedChange, Update>(trackedChange); });
    }

    await this.Context.SaveChangesAsync<TrackedChange>();

    // we do not raise events for TrackedChange entities
    //raiseEvent.Invoke();
  }

  public async Task Delete(TrackedChange trackedChange)
  {
    this.Context.Remove(trackedChange);
    await this.Context.SaveChangesAsync<TrackedChange>();
  }

}