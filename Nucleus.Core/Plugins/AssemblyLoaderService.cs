using Nucleus.Abstractions;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Loader;

namespace Nucleus.Core.Plugins;

/// <summary>
/// Class which provides access to <cref="AssemblyLoader" /> functions via dependency injection.
/// </summary>
public class AssemblyLoaderService : IAssemblyLoader
{
  public IEnumerable<Type> GetTypes()
  {
    return AssemblyLoader.GetTypes();
  }

  public IEnumerable<Type> GetTypes<T>()
  {
    return AssemblyLoader.GetTypes<T>();
  }

  public IEnumerable<Type> GetTypesWithAttribute<TAttribute>() where TAttribute : Attribute
  {
    return AssemblyLoader.GetTypesWithAttribute<TAttribute>();
  }

  public IEnumerable<Type> GetTypesWithAttribute<TAttribute>(Assembly assembly) where TAttribute : Attribute
  {
    return AssemblyLoader.GetTypesWithAttribute<TAttribute>(assembly);
  }

  public AssemblyLoadContext[] ListExtensionLoadContexts()
  {
    return AssemblyLoader.ListExtensionLoadContexts();
  }
}
