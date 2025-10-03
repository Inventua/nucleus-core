using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions.EventHandlers;
using Nucleus.Abstractions.EventHandlers.SystemEventTypes;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions.ChangeTracker.Models;

namespace Nucleus.Extensions.ChangeTracker;

public class EventListener :
  IScopedSystemEventHandler<object, Create>,
  IScopedSystemEventHandler<object, Update>,
  IScopedSystemEventHandler<object, Delete>
{
  private Context Context { get; }
  //private IHttpContextAccessor HttpContextAccessor { get; }
  private ChangeTrackerManager ChangeTrackerManager { get; }

  private readonly static SemaphoreSlim Semaphore = new(1);

  private ClaimsPrincipal User { get; }

  private ILogger Logger { get; }

  public EventListener(Context context, IHttpContextAccessor httpContextAccessor, ChangeTrackerManager changeTrackerManager, ILogger<EventListener> logger)
  {
    this.Context = context;
    //this.HttpContextAccessor = httpContextAccessor;

    // we get the user straight away because the HttpContext may not be available when the event is handled,
    // IScopedSystemEventHandlers run in parallel.
    this.User = httpContextAccessor.HttpContext?.User;
    this.ChangeTrackerManager = changeTrackerManager;
    this.Logger = logger;
  }

  async Task ISystemEventHandler<object, Create>.Invoke(object item)
  {
    try
    {
      Models.TrackedChange change = TrackedChangeExtensions.CreateTrackedChange(this.Context, item, this.User, Models.TrackedChange.ChangeTypes.Create);

      if (change != null)
      {
        await this.ChangeTrackerManager.Save(change);
      }
    }
    catch (Exception ex)
    {
      // we can receive notifications for types that we don't "know" about (from extensions, etc) and it is possible to get exceptions
      // when serializing some types to Json, so we need to catch all exceptions here.
      this.Logger.LogDebug(ex, "Error creating TrackedChange for type '{TypeName}', event: Create", item.GetType().FullName);
    }
  }

  async Task ISystemEventHandler<object, Update>.Invoke(object item)
  {
    try
    {
      Models.TrackedChange change = TrackedChangeExtensions.CreateTrackedChange(this.Context, item, this.User, Models.TrackedChange.ChangeTypes.Update);

      if (change != null)
      {
        // try to generate a delta

        // we use a lock because we can receive multiple events for the same entity in quick succession, and they are handled in parallel,
        // we need to be able to deal with them in sequence so we can ignore updates that don't actually change anything.        
        if (await Semaphore.WaitAsync(TimeSpan.FromSeconds(2)))
        {
          try
          {
            TrackedChange previousChange = await this.ChangeTrackerManager.GetLatest(this.Context.Site, change.EntityId, change.EntityType);
            if (previousChange != null)
            {
              change.GenerateDelta(previousChange);
            }

            // if there are no changes from the previous one, don't save the update
            if (previousChange != null && change.Delta == null)
            {
              this.Logger.LogTrace("Ignored update event with no changes for {type}, {id}", change.EntityType, change.EntityId);
            }
            else
            {
              await this.ChangeTrackerManager.Save(change);
            }

          }
          finally
          {
            Semaphore.Release();
          }
        }
      }
    }
    catch (Exception ex)
    {
      // we can receive notifications for types that we don't "know" about (from extensions, etc) and it is possible to get exceptions
      // when serializing some types to Json, so we need to catch all exceptions here.
      this.Logger.LogDebug(ex, "Error creating TrackedChange for type '{TypeName}', event: Update", item.GetType().FullName);
    }
  }

  async Task ISystemEventHandler<object, Delete>.Invoke(object item)
  {
    try
    {
      Models.TrackedChange change = TrackedChangeExtensions.CreateTrackedChange(this.Context, item, this.User, Models.TrackedChange.ChangeTypes.Delete);

      if (change != null)
      {
        await this.ChangeTrackerManager.Save(change);
      }
    }
    catch (Exception ex)
    {
      // we can receive notifications for types that we don't "know" about (from extensions, etc) and it is possible to get exceptions
      // when serializing some types to Json, so we need to catch all exceptions here.
      this.Logger.LogDebug(ex, "Error creating TrackedChange for type '{TypeName}', event: Delete", item.GetType().FullName);
    }
  }
}
