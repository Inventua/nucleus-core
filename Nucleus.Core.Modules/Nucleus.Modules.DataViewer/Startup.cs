using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Nucleus.Data.Common;
using Nucleus.Data.EntityFramework;
using Nucleus.Modules.DataViewer.DataSources;
using Nucleus.Modules.DataViewer.DataSources.Database;
using Nucleus.Modules.DataViewer.DataSources.WebApi;
using Nucleus.Modules.DataViewer.DataProviders;

[assembly: HostingStartup(typeof(Nucleus.Modules.DataViewer.Startup))]

namespace Nucleus.Modules.DataViewer;
public class Startup : IHostingStartup
{
  public void Configure(IWebHostBuilder builder)
  {
    builder.ConfigureServices((context, services) =>
    {
      services.AddSingleton<DataViewerManager>();
      services.AddDataProvider<IDataViewerDataProvider, DataProviders.DataViewerDataProvider, DataProviders.DataViewerDbContext>(context.Configuration);

      services.AddTransient<IDataSource, WebApiDataSource>();
      services.AddTransient<WebApiDataSourceSettings>();

      services.AddTransient<IDataSource, DatabaseDataSource>();
      services.AddTransient<DatabaseDataSourceSettings>();


    });
  }
}
