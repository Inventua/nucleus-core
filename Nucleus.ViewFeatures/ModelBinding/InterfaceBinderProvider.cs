using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Nucleus.ViewFeatures.ModelBinding;

// based on code from https://github.com/dotnet/aspnetcore/issues/48673

/// <summary>
/// Model binder provider for interface implementations. This class works with <see cref="InterfaceModelBinder"/> 
/// to bind to the concrete implementation of the interface specified by <typeparamref name="T"/>, using the request 
/// value specifed by typeNameItemKey in the constructor.
/// </summary>
public class InterfaceBinderProvider<T> : IModelBinderProvider
  where T: class
{
  private readonly string TypeNameItemKey;
  private readonly IEnumerable<Type> InterfaceImplementations;

  /// <summary>
  /// Initializes a new instance of the <see cref="InterfaceBinderProvider{T}"/> class. <paramref name="typeNameItemKey"/> specifies 
  /// the key (form variable) from the Http request which contains the type name of the concrete implementation of <typeparamref name="T"/>.
  /// </summary>
  /// <param name="typeNameItemKey"></param>
  public InterfaceBinderProvider(string typeNameItemKey)
  {
    this.TypeNameItemKey = typeNameItemKey;
    this.InterfaceImplementations = GetImplementations();
  }

  private static IEnumerable<Type> GetImplementations()
  {
    IEnumerable<Type> providers = System.Runtime.Loader.AssemblyLoadContext.All
      .SelectMany(context => context.Assemblies)
      .SelectMany(assm => GetTypes(assm)
        .Where(type => typeof(T).IsAssignableFrom(type) && !type.Equals(typeof(T))));

    return providers;
  }

  private static Type[] GetTypes(System.Reflection.Assembly assembly)
  {
    try
    {
      return assembly.GetExportedTypes();
    }
    catch (System.Reflection.ReflectionTypeLoadException)
    {
      return [];
    }
  }

  /// <inheritDoc />
  public IModelBinder GetBinder(ModelBinderProviderContext context)
  {
    if (context.Metadata.ModelType == typeof(T))
    {
      // Get the model binder for the concrete implementation
      Dictionary<Type, (ModelMetadata, IModelBinder)> binders = [];
           
      foreach (Type type in this.InterfaceImplementations)
      {
        ModelMetadata metadata = context.MetadataProvider.GetMetadataForType(type);
        // Get the binder 
        IModelBinder binder = context.CreateBinder(metadata);
        binders.Add(type, (metadata, binder));
      }

      // Create the binder, passing in the dictionary of binders for the concrete types
      return new InterfaceModelBinder(this.TypeNameItemKey, binders);
    }

    return null;
  }
}
