using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;
using Nucleus.LoadBalancing.DataProviders;
using Nucleus.LoadBalancing.Models;
using Nucleus.Abstractions.Managers;
using Nucleus.Data.Common;

namespace Nucleus.LoadBalancing
{
  /// <summary>
  /// Provides functions to manage database data for <see cref="Server"/>s.
  /// </summary>
  public class LoadBalancingManager
  {
    private IDataProviderFactory DataProviderFactory { get; }
    private ICacheManager CacheManager { get; }

    // this class (LoadBalancingManager) is added to dependency injection as a singleton, so this act the same way as a static
    internal readonly Guid Identity = Guid.NewGuid();

    public LoadBalancingManager(IDataProviderFactory dataProviderFactory, ICacheManager cacheManager)
    {
      this.CacheManager = cacheManager;
      this.DataProviderFactory = dataProviderFactory;
    }

    /// <summary>
    /// Create a new <see cref="Server"/> with default values.
    /// </summary>
    /// <param name="site"></param>
    /// <returns></returns>
    /// <remarks>
    /// The new <see cref="Server"/> is not saved to the database until you call <see cref="Save(Site, Server)"/>.
    /// </remarks>
    public Task<Server> CreateNew()
    {
      Server result = new();

      return Task.FromResult(result);
    }

    
    /// <summary>
    /// List all <see cref="Server"/>s for the specified module.
    /// </summary>
    /// <param name="module"></param>		
    /// <returns></returns>
    public async Task<List<Server>> ListServers()
    {
      return await this.CacheManager.ServersCache().GetAsync(CacheExtensions.CACHE_KEY, async key =>
      {
        using (ILoadBalancingDataProvider provider = this.DataProviderFactory.CreateProvider<ILoadBalancingDataProvider>())
        {
          return await provider.ListServers();
        }
      });

    }

    /// <summary>
    /// Create or update a <see cref="Server"/>.
    /// </summary>
    /// <param name="module"></param>
    /// <param name="server"></param>
    public async Task SaveServers(List<Server> servers)
    {
      List<Server> originalList = await this.ListServers();

      foreach (Server deletedServer in originalList.ExceptBy(servers.Select(server => server.Id), server => server.Id))
      {
        await this.DeleteServer(deletedServer);
      }

      foreach (Server server in servers)
      {
        await this.SaveServer(server);
      }
    }

    /// <summary>
    /// Create or update a <see cref="Server"/>.
    /// </summary>
    /// <param name="server"></param>
    private async Task SaveServer(Server server)
    {
      using (ILoadBalancingDataProvider provider = this.DataProviderFactory.CreateProvider<ILoadBalancingDataProvider>())
      {
        await provider.SaveServer(server);
      }

      this.CacheManager.ServersCache().Clear(); ;
    }


    /// <summary>
    /// Delete the specifed <see cref="Server"/> from the database.
    /// </summary>
    /// <param name="Server"></param>
    public async Task DeleteServer(Server server)
    {
      using (ILoadBalancingDataProvider provider = this.DataProviderFactory.CreateProvider<ILoadBalancingDataProvider>())
      {
        await provider.DeleteServer(server);
      }

      this.CacheManager.ServersCache().Clear();
    }
  }
}
