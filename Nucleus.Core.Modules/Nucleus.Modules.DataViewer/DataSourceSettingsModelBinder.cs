using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Modules.DataViewer.DataSources;

namespace Nucleus.Modules.DataViewer;

// https://learn.microsoft.com/en-us/aspnet/core/mvc/advanced/custom-model-binding?view=aspnetcore-9.0

public class DataSourceSettingsModelBinder : IModelBinder
{
  //private Context Context { get; }
  //private IEnumerable<IDataSource> DataSources { get; }
  private Dictionary<Type, (ModelMetadata, IModelBinder)> Binders { get; }
  //private MvcOptions Options { get; }

  public DataSourceSettingsModelBinder(Dictionary<Type, (ModelMetadata, IModelBinder)> binders)
  {
    this.Binders = binders;
  }
  //public DataSourceSettingsModelBinder(Context context, MvcOptions options, IEnumerable<IDataSource> dataSources)//, Dictionary<Type, (ModelMetadata, IModelBinder)> binders)
  //{
  //  this.Context = context;
  //  this.DataSources = dataSources;
  //  this.Options = options;
  //  //this.Binders = binders;
  //}

  //public IModelBinder GetBinder(ModelBinderProviderContext context)
  //{
  //  IEnumerable<Type> subclasses = this.DataSources
  //    .Select(ds => ds.GetSettings(this.Context.Module).GetType());

  //  var binders = new Dictionary<Type, (ModelMetadata, IModelBinder)>();
  //  foreach (var type in subclasses)
  //  {
  //    var modelMetadata = context.MetadataProvider.GetMetadataForType(type);
  //    binders[type] = (modelMetadata, context.CreateBinder(modelMetadata));
  //  }

  //  return new DataSourceSettingsModelBinder(this.Context, this.DataSources, binders);
  //}


  public async Task BindModelAsync(ModelBindingContext bindingContext)
  {
    if (bindingContext == null)
    {
      throw new ArgumentNullException(nameof(bindingContext));
    }

    Context nucleusContext = nucleusContext = bindingContext.HttpContext.RequestServices.GetService<Context>();
    IEnumerable<IDataSource> dataSources = bindingContext.HttpContext.RequestServices.GetServices<IDataSource>();
    string typeName = bindingContext.HttpContext.Request.Form["DataSourceType"];

    var modelName = bindingContext.ModelName;
        

    if (String.IsNullOrEmpty(typeName))
    {
      return;
    }

IDataSource selected = dataSources.Where(dataSources => dataSources.GetType().ShortTypeName() == typeName).FirstOrDefault();
      IDataSourceSettings settings = await selected.GetSettings(nucleusContext.Module);

    //using (var scope = bindingContext.EnterNestedScope(bindingContext.ModelMetadata, modelName, modelName, settings))
    //{

      (ModelMetadata, IModelBinder) newBinder = this.Binders[settings.GetType()];

      var newBindingContext = DefaultModelBindingContext.CreateBindingContext(
              bindingContext.ActionContext,
              bindingContext.ValueProvider,
              newBinder.Item1,
              bindingInfo: null,
              bindingContext.ModelName);

      await newBinder.Item2.BindModelAsync(newBindingContext);
      bindingContext.Result = newBindingContext.Result;
    
    if (newBindingContext.Result.IsModelSet)
    {
      // Setting the ValidationState ensures properties on derived types are correctly 
      bindingContext.ValidationState[newBindingContext.Result.Model!] = new ValidationStateEntry
      {
        Metadata = newBinder.Item1
      };
    }
    //bindingContext.Result = ModelBindingResult.Success(settings);
  }
  //}

}
