using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Office2016.Excel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Modules.DataViewer.DataSources;
using Nucleus.Modules.DataViewer.DataSources.Database;
using Nucleus.Modules.DataViewer.DataSources.File;
using Nucleus.Modules.DataViewer.DataSources.WebApi;

namespace Nucleus.Modules.DataViewer;

internal class DataSourceSettingsBinderProvider : IModelBinderProvider
{
  //protected Context Context { get; }
  //protected IEnumerable<IDataSource> DataSources { get; }

  //public DataSourceSettingsBinderProvider(Context context, IEnumerable<IDataSource> dataSource)
  //{
  //  this.Context = context;
  //  this.DataSources = dataSource;
  //}

  public IModelBinder? GetBinder(ModelBinderProviderContext context)
  {
    if (context.Metadata.ModelType == typeof(IDataSourceSettings))
    {
      //Context nucleusContext= nucleusContext = context.Services.GetService<Context>();
      //IEnumerable<IDataSource> dataSources = context.Services.GetServices<IDataSource>();
      //HttpContext httpContext = context.Services.GetService<IHttpContextAccessor>().HttpContext;
      //string typeName = httpContext.Request.HttpContext.Request.Form["DataSourceType"];

      //IDataSource selected = dataSources.Where(dataSources => dataSources.GetType().ShortTypeName() == typeName).FirstOrDefault();
      //IDataSourceSettings settings = selected.GetSettings(nucleusContext?.Module)
      //  .GetAwaiter()
      //  .GetResult(); 

      // Get the model binder for the concrete person
      Dictionary<Type, (ModelMetadata, IModelBinder)> binders = [];

      List<Type> types = [typeof(FileDataSourceSettings), typeof(DatabaseDataSourceSettings), typeof(WebApiDataSourceSettings)];
      foreach (Type type in types)
      {
        var metadata = context.MetadataProvider.GetMetadataForType(type);
        // Get the binder 
        IModelBinder binder = context.CreateBinder(metadata);
        binders.Add(type, (metadata, binder));
      }

      // https://github.com/dotnet/aspnetcore/issues/48673

      // Wrap the binder in a custom binder that will return the result for IPerson
      //return new DataSourceSettingsModelBinder(metadata, binder);
      return new DataSourceSettingsModelBinder(binders);
    }
    return null;
  }
}
