using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Nucleus.ViewFeatures.ModelBinding;

/// <summary>
/// Model binder for interface implementations. This implementation works with <see cref="InterfaceBinderProvider{T}"/>
/// to bind to the appropriate concrete implementation of an interface. The interface type and type name key are specifed in 
/// the constructor for <see cref="InterfaceBinderProvider{T}"/>
/// </summary>
public class InterfaceModelBinder : IModelBinder
{
  private string TypeNameItemKey { get; }

  private Dictionary<Type, (ModelMetadata, IModelBinder)> Binders { get; }
  
  /// <summary>
  /// Initializes a new instance of the <see cref="InterfaceModelBinder"/> class.
  /// </summary>
  /// <param name="typeNameItemKey"></param>
  /// <param name="binders"></param>
  internal InterfaceModelBinder(string typeNameItemKey, Dictionary<Type, (ModelMetadata, IModelBinder)> binders)
  {
    this.TypeNameItemKey = typeNameItemKey;
    this.Binders = binders;
  }
  
  /// <inheritDoc/>
  public async Task BindModelAsync(ModelBindingContext bindingContext)
  {
    ArgumentNullException.ThrowIfNull(bindingContext);

    // Get the type name from the request
    string typeName = bindingContext.ValueProvider.GetValue(this.TypeNameItemKey).FirstValue;

    if (String.IsNullOrEmpty(typeName))
    {
      return;
    }

    // Find a binder for the type
    (ModelMetadata, IModelBinder) newBinder = this.Binders[Type.GetType(typeName)];

    // Create a new binding context for the concrete type, then use the binder to deserialize the values
    ModelBindingContext newBindingContext = DefaultModelBindingContext.CreateBindingContext(
            bindingContext.ActionContext,
            bindingContext.ValueProvider,
            newBinder.Item1,
            bindingInfo: null,
            bindingContext.ModelName);

    await newBinder.Item2.BindModelAsync(newBindingContext);
    bindingContext.Result = newBindingContext.Result;

    if (newBindingContext.Result.IsModelSet)
    {
      bindingContext.ValidationState[newBindingContext.Result.Model!] = new ValidationStateEntry
      {
        Metadata = newBinder.Item1
      };
    }
  }
}
