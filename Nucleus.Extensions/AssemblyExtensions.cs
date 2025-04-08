using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace Nucleus.Extensions;

/// <summary>
/// The AssemblyExtensions class extends the System.Assembly class and provides easy access to assembly attributes.
/// </summary>
public static class AssemblyExtensions
{
  /// <summary>
  /// Gets an assembly attribute.
  /// </summary>
  /// <param name="assembly">The <see href="https://docs.microsoft.com/en-us/dotnet/api/system.reflection.assembly">Assembly</see> to read data from.</param>
  /// <returns></returns>
  /// <remarks>
  /// The attribute specified by <typeparamref name="TAttribute"/> must have AllowMultiple=false and AttributeTargets=AttributeTargets.Assembly.
  /// </remarks>
  public static TAttribute GetAttribute<TAttribute>(this Assembly assembly)
  where TAttribute : Attribute
  {
    AttributeUsageAttribute attributeUsage = typeof(TAttribute).GetCustomAttribute<AttributeUsageAttribute>();

    if (attributeUsage != null && !attributeUsage.ValidOn.HasFlag(AttributeTargets.Assembly))
    {
      throw new ArgumentException("Attribute is not valid for assemblies.", nameof(TAttribute));
    }

    if (attributeUsage != null && attributeUsage.AllowMultiple)
    {
      throw new ArgumentException("Attribute allows multiple instances, use GetAttributes().", nameof(TAttribute));
    }

    return assembly.GetCustomAttribute<TAttribute>() as TAttribute;
  }

  /// <summary>
  /// Gets an assembly attribute.
  /// </summary>
  /// <param name="assembly">The <see href="https://docs.microsoft.com/en-us/dotnet/api/system.reflection.assembly">Assembly</see> to read data from.</param>
  /// <param name="propertyAccessorExpression"></param>
  /// <returns></returns>
  /// <remarks>
  /// The attribute specified by <typeparamref name="TAttribute"/> must have AllowMultiple=false and AttributeTargets=AttributeTargets.Assembly.
  /// </remarks>
  public static TResult GetAttribute<TAttribute, TResult>(this Assembly assembly, Expression<Func<TAttribute, TResult>> propertyAccessorExpression)
  where TAttribute : Attribute
  where TResult : class
  {
    TAttribute attr = GetAttribute<TAttribute>(assembly);
    return (attr == null ? default : propertyAccessorExpression.Compile().Invoke(attr) as TResult);
  }

  /// <summary>
  /// Gets a list of the specified assembly attribute.
  /// </summary>
  /// <param name="assembly">The <see href="https://docs.microsoft.com/en-us/dotnet/api/system.reflection.assembly">Assembly</see> to read data from.</param>
  /// <returns></returns>
  /// <remarks>
  /// Use this overload when the attribute specified by <typeparamref name="TAttribute"/> has AllowMultiple=true.
  /// </remarks>
  public static IEnumerable<TAttribute> GetAttributes<TAttribute>(this Assembly assembly)
  where TAttribute : Attribute
  {
    AttributeUsageAttribute attributeType = typeof(TAttribute).GetCustomAttribute<AttributeUsageAttribute>();

    if (attributeType != null && !attributeType.ValidOn.HasFlag(AttributeTargets.Assembly))
    {
      throw new ArgumentException("Attribute is not valid for assemblies.", nameof(TAttribute));
    }

    return assembly.GetCustomAttributes<TAttribute>() as IEnumerable<TAttribute>;
  }

  /// <summary>
  /// Gets the assembly product name.
  /// </summary>
  /// <param name="assembly">The <see href="https://docs.microsoft.com/en-us/dotnet/api/system.reflection.assembly">Assembly</see> to read data from.</param>
  /// <returns type="string"></returns>
  public static string Product(this Assembly assembly)
  {
    return assembly.GetAttribute<AssemblyProductAttribute, string>(attribute => attribute.Product);
  }

  /// <summary>
  /// Gets the assembly description.
  /// </summary>
  /// <param name="assembly">The <see href="https://docs.microsoft.com/en-us/dotnet/api/system.reflection.assembly">Assembly</see> to read data from.</param>
  /// <returns type="string"></returns>
  public static string Description(this Assembly assembly)
  {
    return assembly.GetAttribute<AssemblyDescriptionAttribute, string>(attribute => attribute.Description);
  }

  /// <summary>
  /// Gets the assembly product name.
  /// </summary>
  /// <param name="assembly">The <see href="https://docs.microsoft.com/en-us/dotnet/api/system.reflection.assembly">Assembly</see> to read data from.</param>
  /// <returns type="string"></returns>
  public static string Repository(this Assembly assembly)
  {
    return assembly.GetAttributes<AssemblyMetadataAttribute>()
      .Where(attr => attr.Key == "RepositoryUrl")
      .FirstOrDefault()
      ?.Value;
  }


  /// <summary>
  /// Gets the assembly title.
  /// </summary>
  /// <param name="assembly">The <see href="https://docs.microsoft.com/en-us/dotnet/api/system.reflection.assembly">Assembly</see> to read data from.</param>
  /// <returns></returns>
  public static string Title(this Assembly assembly)
  {
    return assembly.GetAttribute<AssemblyTitleAttribute, string>(attribute => attribute.Title);
  }

  /// <summary>
  /// Gets the assembly company.
  /// </summary>
  /// <param name="assembly">The <see href="https://docs.microsoft.com/en-us/dotnet/api/system.reflection.assembly">Assembly</see> to read data from.</param>
  /// <returns></returns>
  public static string Company(this Assembly assembly)
  {
    return assembly.GetAttribute<AssemblyCompanyAttribute, string>(attribute => attribute.Company);
  }

  /// <summary>
  /// Gets the assembly version.
  /// </summary>
  /// <param name="assembly">The <see href="https://docs.microsoft.com/en-us/dotnet/api/system.reflection.assembly">Assembly</see> to read data from.</param>
  /// <returns></returns>
  public static string Version(this Assembly assembly)
  {
    AssemblyInformationalVersionAttribute attr = assembly.GetAttribute<AssemblyInformationalVersionAttribute>();
    return System.Text.RegularExpressions.Regex.Match(attr?.InformationalVersion ?? "", "(?<version>[^+]*)")?.Value ?? String.Empty;
  }

  /// <summary>
  /// Gets the assembly copyright.
  /// </summary>
  /// <param name="assembly">The <see href="https://docs.microsoft.com/en-us/dotnet/api/system.reflection.assembly">Assembly</see> to read data from.</param>
  /// <returns></returns>
  public static string Copyright(this Assembly assembly)
  {
    return assembly.GetAttribute<AssemblyCopyrightAttribute, string>(attribute => attribute.Copyright);
  }

  /// <summary>
  /// Gets the assembly name and version.
  /// </summary>
  /// <param name="assembly">The <see href="https://docs.microsoft.com/en-us/dotnet/api/system.reflection.assembly">Assembly</see> to read data from.</param>
  /// <returns></returns>
  /// <remarks>
  /// This value is typically used in application log messages.
  /// </remarks>
  public static string ShortName(this Assembly assembly)
  {
    return ($"{assembly.ManifestModule} version {assembly.Version()}");
  }

  /// <summary>
  /// Returns the assembly name, version and relative location.
  /// </summary>
  /// <param name="assembly"></param>
  /// <returns></returns>
  /// This value is typically used in application log messages.
  public static string LogName(this Assembly assembly)
  {
    return $"{assembly.ShortName()} [{System.IO.Path.GetRelativePath(Environment.CurrentDirectory, assembly.Location)}]";
  }
}
