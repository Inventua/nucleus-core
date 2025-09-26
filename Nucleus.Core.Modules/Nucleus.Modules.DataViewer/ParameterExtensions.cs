using System;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using static Nucleus.Modules.DataViewer.Models.Parameter;

namespace Nucleus.Modules.DataViewer;

public static  class ParameterExtensions
{

  public static object GetParameterValue(this Models.Parameter parameter, HttpRequest httpRequest, Nucleus.Abstractions.Conversion.ITokenReplacementHandler tokenReplacementHandler)
  {
    object derivedValue = null;

    string value = tokenReplacementHandler.ReplaceTokens(ReplaceParameterSpecialValues(parameter, httpRequest));

    switch (value)
    {
      case "":
        derivedValue = parameter.DefaultValue;
        break;

      default:
        derivedValue = value;
        break;
    }

    if (derivedValue?.ToString() == "null")
    {
      derivedValue = null;
    }

    return ConvertValue(parameter, derivedValue == null ? parameter.DefaultValue : derivedValue);
  }

  private static object ConvertValue(this Models.Parameter parameter, object value)
  {
    switch (parameter.Type)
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

  /// <summary>
  /// Replaces tokens in the provided value using all registered token replacement services.
  /// </summary>
  /// <param name="content"></param>
  /// <returns></returns>  
  public static string ReplaceParameterSpecialValues(Models.Parameter parameter, HttpRequest httpRequest)
  {
    // match pattern: [token,format,default] 
    return (string.IsNullOrEmpty(parameter.Value))
    ? parameter.Value
    : Regex.Replace(parameter.Value, @"\[(?<token>[^,\]]+)(,)?(?<format>(?:[^\\\],]|\\,)*)(,)?(?<default>[^\]]+)?\]", (Match match) =>  ParameterSpecialValueMatchEvaluator(match, parameter, httpRequest));
  }

  /// <summary>
  /// Evaluates a regex match from the and returns a replacement value for the token from a <see cref="ITokenReplacer"/> 
  /// implementation. If no token replacer is found for the token, return the value of the original match.
  /// </summary>
  /// <param name="match"></param>
  /// <returns></returns>
  private static string ParameterSpecialValueMatchEvaluator(Match match, Models.Parameter parameter, HttpRequest httpRequest)
  {
    string token = match.Groups["token"].Value;
    string format = match.Groups["format"].Value.Replace(@"\,", ",");
    string defaultValue = match.Groups["default"]?.Value;

    string value = GetParameterTokenValue(token, httpRequest);

    if (!string.IsNullOrEmpty(value))
    {
      value = String.Format(value, format);
    }
    else if (!string.IsNullOrEmpty(parameter.DefaultValue))
    {
      value = parameter.DefaultValue;
    }
    else if (!string.IsNullOrEmpty(defaultValue))
    {
      value = defaultValue;
    }

    if (!string.IsNullOrEmpty(value) && !String.IsNullOrEmpty(format))
    {
      value = String.Format(format, value);
    }

    // no value was found for the token, return the original match
    return String.IsNullOrEmpty(value) ? match.Value : value; 
    
  }

  private static string GetParameterTokenValue(string token, HttpRequest httpRequest)
  {
    if (token.StartsWith("query:", StringComparison.OrdinalIgnoreCase))
    {
      string key = token.Substring("query:".Length);
      if (httpRequest.Query.ContainsKey(key))
      {
        return httpRequest.Query[key];
      }
    }
    else if (token.StartsWith("form:", StringComparison.OrdinalIgnoreCase))
    {
      string key = token.Substring("form:".Length);
      if (httpRequest.HasFormContentType && httpRequest.Form.ContainsKey(key))
      {
        return httpRequest.Form[key];
      }
    }    

    return null;
  }


}
