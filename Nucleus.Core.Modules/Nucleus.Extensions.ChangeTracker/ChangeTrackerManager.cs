using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Data.Common;
using Nucleus.Extensions.ChangeTracker.DataProviders;
using Nucleus.Extensions.ChangeTracker.Models;

namespace Nucleus.Extensions.ChangeTracker;
/// <summary>
/// Provides functions to manage database data.
/// </summary>
public class ChangeTrackerManager
{
  private IDataProviderFactory DataProviderFactory { get; }
  private ICacheManager CacheManager { get; }

  public ChangeTrackerManager(IDataProviderFactory dataProviderFactory, ICacheManager cacheManager)
  {
    this.CacheManager = cacheManager;
    this.DataProviderFactory = dataProviderFactory;
  }

  public async Task<TrackedChange> GetLatest(Site site, string entityID, string entityType)
  {
    using (IChangeTrackerDataProvider provider = this.DataProviderFactory.CreateProvider<IChangeTrackerDataProvider>())
    {
      return await provider.GetLatest(site, entityID, entityType);
    }
  }

  public async Task<List<TrackedChange>> List(Site site)
  {
    using (IChangeTrackerDataProvider provider = this.DataProviderFactory.CreateProvider<IChangeTrackerDataProvider>())
    {
      return await provider.List(site);
    }
  }

  public async Task<List<TrackedChange>> List(Site site, Page page)
  {
    using (IChangeTrackerDataProvider provider = this.DataProviderFactory.CreateProvider<IChangeTrackerDataProvider>())
    {
      return await provider.List(site, page);
    }
  }

  /// <summary>
  /// Create a <see cref="TrackedChange"/>.
  /// </summary>
  /// <param name="site"></param> 
  /// <param name="TrackedChange"></param>
  public async Task Save(TrackedChange trackedChange)
  {
    using (IChangeTrackerDataProvider provider = this.DataProviderFactory.CreateProvider<IChangeTrackerDataProvider>())
    {
      await provider.Save(trackedChange);
    }
  }
}
