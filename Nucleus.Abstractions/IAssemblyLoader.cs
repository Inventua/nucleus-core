using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Loader;

namespace Nucleus.Abstractions;

/// <summary>
/// Interface which provides access to the core assembly loader. The an implementation of this interface 
/// is available via dependency injection.
/// </summary>
/// <remarks>
/// This interface is used by the system information page.
/// </remarks>
public interface IAssemblyLoader
{
  /// <summary>
  /// Retrieves an enumerable collection of types defined in assemblies in the main application 
  /// (/bin) folder and in extension (/Extensions/*/bin) folders.
  /// </summary>
  /// <remarks>This method can be used to dynamically discover types at runtime, which is useful for
  /// reflection-based operations. It does not include types from referenced assemblies.</remarks>
  /// <returns>An enumerable collection of <see cref="Type"/> objects representing the types defined in the assembly. The
  /// collection may be empty if no types are defined.</returns>
  public IEnumerable<Type> GetTypes();

  /// <summary>
  /// Return a list of types which implement the class specified by T, but are not T. 
  /// </summary>
  /// <typeparam name="T">The type to search for.</typeparam>
  /// <returns>A list of .Net types which implement T.</returns>
  public IEnumerable<Type> GetTypes<T>();

  /// <summary>
  /// Return a list of types which have the specified attribute assigned. 
  /// </summary>
  /// <typeparam name="TAttribute">The System.Attribute type which is assigned to the returned classes.</typeparam>
  /// <returns>A list of .Net types which have the attribute specified by <typeparamref name="TAttribute"/>.</returns>
  public IEnumerable<Type> GetTypesWithAttribute<TAttribute>()
    where TAttribute : Attribute;  

  /// <summary>
  /// Return a list of types in the specified <paramref name="assembly"/> which have the specified attribute assigned. 
  /// </summary>
  /// <typeparam name="TAttribute"></typeparam>
  /// <param name="assembly"></param>
  /// <returns></returns>
  public IEnumerable<Type> GetTypesWithAttribute<TAttribute>(Assembly assembly)
    where TAttribute : Attribute;  

  /// <summary>
  /// List the <see cref="AssemblyLoadContext"/> instances used to load extension assemblies. This 
  /// is used by the system information page.
  /// </summary>
  /// <returns></returns>
  public AssemblyLoadContext[] ListExtensionLoadContexts();
}
