using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Nucleus.Modules.DataViewer.DataSources;
using Nucleus.Modules.DataViewer.DataSources.Database;
using Nucleus.Modules.DataViewer.DataSources.WebApi;

[assembly: HostingStartup(typeof(Nucleus.Modules.DataViewer.Startup))]

namespace Nucleus.Modules.DataViewer;
public class Startup : IHostingStartup
{
  public void Configure(IWebHostBuilder builder)
  {
    builder.ConfigureServices((context, services) =>
    {
      services.AddTransient<IDataSource, WebApiDataSource>();
      services.AddScoped<WebApiDataSourceSettings>();

      services.AddTransient<IDataSource, DatabaseDataSource>();
      services.AddScoped<DatabaseDataSourceSettings>();


    });
  }
}
