using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Nucleus.Abstractions.EventHandlers;
using Nucleus.Abstractions.EventHandlers.SystemEventTypes;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Search;
using Nucleus.Data.EntityFramework;
using Nucleus.Modules.Forums.DataProviders;

[assembly: HostingStartup(typeof(Nucleus.Modules.Forums.Startup))]

namespace Nucleus.Modules.Forums;

public class Startup : IHostingStartup
{
  public void Configure(IWebHostBuilder builder)
  {
    builder.ConfigureServices((context, services) =>
    {
      // Add forum services, data provider
      services.AddSingleton<GroupsManager>();
      services.AddSingleton<ForumsManager>();
      services.AddDataProvider<IForumsDataProvider, DataProviders.ForumsDataProvider, DataProviders.ForumsDbContext>(context.Configuration);

      // search content producer
      services.AddTransient<IContentMetaDataProducer, ForumsMetaDataProducer>();

      // Event handlers manage the mail queue
      services.AddSingletonSystemEventHandler<Models.Post, Create, EventHandlers.CreatePostEventHandler>();
      services.AddSingletonSystemEventHandler<Models.Reply, Create, EventHandlers.CreateReplyEventHandler>();

      services.AddSingletonSystemEventHandler<Models.Post, Approved, EventHandlers.ApprovedPostEventHandler>();
      services.AddSingletonSystemEventHandler<Models.Reply, Approved, EventHandlers.ApprovedReplyEventHandler>();

      services.AddSingletonSystemEventHandler<Models.Post, Rejected, EventHandlers.RejectedPostEventHandler>();
      services.AddSingletonSystemEventHandler<Models.Reply, Rejected, EventHandlers.RejectedReplyEventHandler>();

      // special event handler for role updates
      services.AddSingletonSystemEventHandler<Role, Update, EventHandlers.RoleUpdateEventHandler>();

    });
  }
}
