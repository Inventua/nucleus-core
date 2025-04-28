using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;
using Nucleus.Modules.Maps.DataProviders;
using Nucleus.Modules.Maps.Models;
using Nucleus.Abstractions.Managers;
using Nucleus.Data.Common;

namespace Nucleus.Modules.Maps
{
  /// <summary>
  /// Provides functions to manage database data for <see cref="MapMarker"/>s.
  /// </summary>
  public class MapsManager
  {
    private IDataProviderFactory DataProviderFactory { get; }
    private ICacheManager CacheManager { get; }

    public MapsManager(IDataProviderFactory dataProviderFactory, ICacheManager cacheManager)
    {
      this.CacheManager = cacheManager;
      this.DataProviderFactory = dataProviderFactory;
    }

    /// <summary>
    /// Create a new <see cref="MapMarker"/> with default values.
    /// </summary>
    /// <param name="site"></param>
    /// <returns></returns>
    /// <remarks>
    /// The new <see cref="MapMarker"/> is not saved to the database until you call <see cref="Save(Site, MapMarker)"/>.
    /// </remarks>
    public Task<MapMarker> CreateNew()
    {
      MapMarker result = new();

      return Task.FromResult(result);
    }

    /// <summary>
    /// List all <see cref="MapMarker"/>s for the specified module.
    /// </summary>
    /// <param name="module"></param>		
    /// <returns></returns>
    public async Task<IEnumerable<MapMarker>> ListMarkers(PageModule module)
    {
      return await this.CacheManager.ModuleMapMarkersCache().GetAsync(module.Id, async id =>
      {
        using (IMapsDataProvider provider = this.DataProviderFactory.CreateProvider<IMapsDataProvider>())
        {
          return await provider.ListMarkers(module);
        }
      });
    }

    /// <summary>
    /// Create or update a <see cref="MapMarker"/>.
    /// </summary>
    /// <param name="module"></param>
    /// <param name="mapMarker"></param>
    public async Task SaveMarkers(PageModule module, List<MapMarker> mapMarkers)
    {
      IEnumerable<MapMarker> originalList = await this.ListMarkers(module);

      foreach (MapMarker deletedMarker in originalList.ExceptBy(mapMarkers.Select(mapMarker => mapMarker.Id), mapMarker => mapMarker.Id))
      {
        await this.DeleteMarker(module, deletedMarker);
      }

      foreach (MapMarker mapMarker in mapMarkers)
      {
        await this.SaveMarker(module, mapMarker);
      }
    }

    /// <summary>
    /// Create or update a <see cref="MapMarker"/>.
    /// </summary>
    /// <param name="module"></param>
    /// <param name="mapMarker"></param>
    private async Task SaveMarker(PageModule module, MapMarker mapMarker)
    {
      using (IMapsDataProvider provider = this.DataProviderFactory.CreateProvider<IMapsDataProvider>())
      {
        await provider.SaveMarker(module, mapMarker);
      }
     
      this.CacheManager.ModuleMapMarkersCache().Remove(module.Id);
    }


    /// <summary>
    /// Delete the specifed <see cref="MapMarker"/> from the database.
    /// </summary>
    /// <param name="MapMarker"></param>
    public async Task DeleteMarker(PageModule module, MapMarker mapMarker)
    {
      using (IMapsDataProvider provider = this.DataProviderFactory.CreateProvider<IMapsDataProvider>())
      {
        await provider.DeleteMarker(mapMarker);
      }

      this.CacheManager.ModuleMapMarkersCache().Remove(module.Id);
    }
  }
}
