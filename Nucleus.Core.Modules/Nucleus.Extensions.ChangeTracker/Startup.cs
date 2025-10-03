using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Nucleus.Data.EntityFramework;
using Nucleus.Extensions.ChangeTracker.DataProviders;
using Nucleus.Abstractions.EventHandlers;
using Nucleus.Abstractions.EventHandlers.SystemEventTypes;

[assembly: HostingStartup(typeof(Nucleus.Extensions.ChangeTracker.Startup))]

namespace Nucleus.Extensions.ChangeTracker;
public class Startup : IHostingStartup
{
  public void Configure(IWebHostBuilder builder)
  {
    builder.ConfigureServices((context, services) =>
    {
      services.AddSingleton<ChangeTrackerManager>();
      services.AddDataProvider<IChangeTrackerDataProvider, DataProviders.ChangeTrackerDataProvider, DataProviders.ChangeTrackerDbContext>(context.Configuration);

      services.AddScoped<EventListener>();
      services.AddScoped<IScopedSystemEventHandler<object, Create>, EventListener>(services => services.GetService<EventListener>());
      services.AddScoped<IScopedSystemEventHandler<object, Update>, EventListener>(services => services.GetService<EventListener>());
      services.AddScoped<IScopedSystemEventHandler<object, Delete>, EventListener>(services => services.GetService<EventListener>());

    });
  }
}