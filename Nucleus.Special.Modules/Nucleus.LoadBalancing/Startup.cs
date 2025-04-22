using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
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
      services.AddSingleton<LoadBalancingManager>();
      services.AddDataProvider<ILoadBalancingDataProvider, DataProviders.LoadBalancingDataProvider, DataProviders.LoadBalancingDbContext>(context.Configuration);

      // configuration
      //services.Configure<Models.Settings>(context.Configuration.GetSection(Models.Settings.Section), binderOptions => binderOptions.BindNonPublicProperties = true);

      services.AddSingleton<CacheUpdateBroadcaster>();

      // system event handlers
      services.AddSingleton<ISingletonSystemEventHandler<CacheClearEventArgs, Nucleus.Abstractions.Models.Cache.CacheEventTypes.CacheClear>, CacheClearEventHandler>();
      services.AddSingleton<ISingletonSystemEventHandler<CacheItemRemoveEventArgs, Nucleus.Abstractions.Models.Cache.CacheEventTypes.CacheItemRemove>, CacheItemRemoveEventHandler>();
    });
  }
}
