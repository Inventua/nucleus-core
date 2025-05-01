using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Nucleus.Abstractions.EventHandlers;
using Nucleus.Abstractions.Models;

[assembly: HostingStartup(typeof(Nucleus.Extensions.IndexNow.Startup))]

namespace Nucleus.Extensions.IndexNow;
public class Startup : IHostingStartup
{
  public void Configure(IWebHostBuilder builder)
  {
    builder.ConfigureServices((context, services) =>
    {
      services.AddSingleton<IndexNowBroadcaster>();

      // system event handlers
      services.AddSingleton<PageEventHandler>();

      services.AddSingleton<ISingletonSystemEventHandler<Page, Nucleus.Abstractions.EventHandlers.SystemEventTypes.Create>>(provider => provider.GetService<PageEventHandler>());
      services.AddSingleton<ISingletonSystemEventHandler<Page, Nucleus.Abstractions.EventHandlers.SystemEventTypes.Update>>(provider => provider.GetService<PageEventHandler>());
      services.AddSingleton<ISingletonSystemEventHandler<Page, Nucleus.Abstractions.EventHandlers.SystemEventTypes.Delete>>(provider => provider.GetService<PageEventHandler>());

      services.AddSingleton<PageModuleEventHandler>();

      services.AddSingleton<ISingletonSystemEventHandler<PageModule, Nucleus.Abstractions.EventHandlers.SystemEventTypes.Create>>(provider => provider.GetService<PageModuleEventHandler>());
      services.AddSingleton<ISingletonSystemEventHandler<PageModule, Nucleus.Abstractions.EventHandlers.SystemEventTypes.Update>>(provider => provider.GetService<PageModuleEventHandler>());
      services.AddSingleton<ISingletonSystemEventHandler<PageModule, Nucleus.Abstractions.EventHandlers.SystemEventTypes.Delete>>(provider => provider.GetService<PageModuleEventHandler>());

      services.AddSingleton<ContentEventHandler>();

      services.AddSingleton<ISingletonSystemEventHandler<Content, Nucleus.Abstractions.EventHandlers.SystemEventTypes.Create>>(provider => provider.GetService<ContentEventHandler>());
      services.AddSingleton<ISingletonSystemEventHandler<Content, Nucleus.Abstractions.EventHandlers.SystemEventTypes.Update>>(provider => provider.GetService<ContentEventHandler>());
      services.AddSingleton<ISingletonSystemEventHandler<Content, Nucleus.Abstractions.EventHandlers.SystemEventTypes.Delete>>(provider => provider.GetService<ContentEventHandler>());

    });
  }
}
