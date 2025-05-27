using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Nucleus.Abstractions.EventHandlers;
using Nucleus.Abstractions.Models.Cache;
using Nucleus.Data.EntityFramework;
using Nucleus.LoadBalancing.DataProviders;

[assembly: HostingStartup(typeof(Nucleus.LoadBalancing.Startup))]

namespace Nucleus.LoadBalancing;

public class Startup : IHostingStartup
{
  public void Configure(IWebHostBuilder builder)
  {
    builder.ConfigureServices((context, services) =>
    {
      // add manager / data providers
      services.AddSingleton<LoadBalancingManager>();
      services.AddDataProvider<ILoadBalancingDataProvider, DataProviders.LoadBalancingDataProvider, DataProviders.LoadBalancingDbContext>(context.Configuration);

      // data protection
      services.AddLoadBalancingDataProtection();

      // add CacheUpdateBroadcaster, which is used by the system event handlers
      services.AddSingleton<CacheUpdateBroadcaster>();

      // system event handlers
      services.AddSingleton<ISingletonSystemEventHandler<CacheClearEventArgs, Nucleus.Abstractions.Models.Cache.CacheEventTypes.CacheClear>, CacheClearEventHandler>();
      services.AddSingleton<ISingletonSystemEventHandler<CacheItemRemoveEventArgs, Nucleus.Abstractions.Models.Cache.CacheEventTypes.CacheItemRemove>, CacheItemRemoveEventHandler>();
    });
  }
}
