using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Nucleus.Modules.DataViewer.Models;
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

  public string Value { get; set; }

  public string DefaultValue { get; set; }

  public ParameterTypes Type { get; set; } = ParameterTypes.String; 

  public Guid ModuleId { get; set; }
  public bool IsDeleted { get; set; } = false;

  public object GetValue(Nucleus.Abstractions.Conversion.ITokenReplacementHandler tokenReplacementHandler)
  {
    object derivedValue = null;
    
    object value = tokenReplacementHandler.ReplaceTokens(this.Value);

    switch(value)
    {
      case "":
        derivedValue = this.DefaultValue;
        break;
              
      default:
        derivedValue = value;
        break;
    }

    if (derivedValue?.ToString() == "null")
    {
      derivedValue = null;
    }

    return ConvertValue(derivedValue==null ? this.DefaultValue : derivedValue);
  }

  private object ConvertValue(object value)
  {
    switch (this.Type)
    {
      case ParameterTypes.String:
        return value?.ToString();
      case ParameterTypes.Int:
        return value != null ? Convert.ToInt32(value) : 0;
      case ParameterTypes.Long:
        return value != null ? Convert.ToInt64(value) : 0L;
      case ParameterTypes.Double:
        return value != null ? Convert.ToDouble(value) : 0.0;
      case ParameterTypes.Decimal:
        return value != null ? Convert.ToDecimal(value) : 0.0m;
      case ParameterTypes.Float:
        return value != null ? Convert.ToSingle(value) : 0.0f;
      case ParameterTypes.Bool:
        if (value is bool boolValue)
        {
          return boolValue;
        }
        else if (value is string stringValue)
        {
          return bool.TryParse(stringValue, out bool parsedValue) ? parsedValue : false;
        }
        return false;
      case ParameterTypes.DateTime:
        return value != null ? Convert.ToDateTime(value) : DateTime.MinValue;
      case ParameterTypes.DateTimeOffset:
        return value != null ? DateTimeOffset.Parse(value.ToString()) : DateTimeOffset.MinValue;
      case ParameterTypes.TimeSpan:
        return value != null ? TimeSpan.Parse(value.ToString()) : TimeSpan.Zero;
      default:
        return value;
    }
  }
}
