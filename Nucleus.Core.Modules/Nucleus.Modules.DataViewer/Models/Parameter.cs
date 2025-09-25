using System;

namespace Nucleus.Modules.DataViewer.Models;

/// <summary>
/// A parameter to be used in the data source query. Different Data Source types use parameters in different ways. For example, the 
/// Web API data source uses parameters to replace tokens in the URL and as query string values, whereas the SQL data source uses 
/// parameters to create SQL parameters.
/// </summary>
public class Parameter
{
  public enum ParameterTypes
  {
    String,
    Int,
    Long,
    Double,
    Decimal,
    Float,
    Bool,
    DateTime,
    DateTimeOffset,
    TimeSpan
  }

  public string Key { get; set; }

  /// <summary>
  /// The value of the parameter. This may contain tokens which are replaced at runtime.
  /// </summary>
  public string Value { get; set; }

  public string DefaultValue { get; set; }

  public ParameterTypes Type { get; set; } = ParameterTypes.String; 

  public Guid ModuleId { get; set; }
  public bool IsDeleted { get; set; } = false;

}
