using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Nucleus.Data.EntityFramework;
using Nucleus.Modules.DataViewer.DataProviders;
using Nucleus.Modules.DataViewer.DataSources;
using Nucleus.Modules.DataViewer.DataSources.Database;
using Nucleus.Modules.DataViewer.DataSources.File;
using Nucleus.Modules.DataViewer.DataSources.WebApi;
using Nucleus.Modules.DataViewer.Parsers;
using Nucleus.ViewFeatures.ModelBinding;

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

      services.AddTransient<IDataSource, FileDataSource>();
      services.AddTransient<FileDataSourceSettings>();

      services.AddSingleton<IParser, CsvParser>();
      services.AddSingleton<IParser, ExcelParser>();
      services.AddSingleton<IParser, JsonParser>();
      services.AddSingleton<IParser, XmlParser>();

      services.AddSingleton<ParserFactory>();

      services.AddControllers(options =>
      {
        // we must insert our Model Binder Provider first in the list so that it gets called before the default providers
        options.ModelBinderProviders.Insert(0, new InterfaceBinderProvider<IDataSourceSettings>(nameof(ViewModels.Settings.DataSourceSettingsType)));
      });
    });
  }
}
