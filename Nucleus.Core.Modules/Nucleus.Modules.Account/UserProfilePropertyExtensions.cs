using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Configuration;
using Nucleus.Extensions;
using System;
using System.Collections.Generic;
using System.Security.Claims;

namespace Nucleus.Modules.Account;

public static class UserProfilePropertyExtensions
{
  private const int PROFILE_VALUE_MAX_LENGTH = 512;
  private const decimal TEXTAREA_AVERAGE_CHARS_PER_LINE = 80;

  /// <summary>
  /// Extension to dynamically create attributes for input controls for user profile properties.
  /// </summary>
  /// <param name="property"></param>
  /// <returns></returns>
  public static Dictionary<string, object> PrepareParameters(this UserProfileProperty property) //, ClaimTypeOptions claimTypeOptions)//, ViewModels.UserProfile viewModel)
  {
    Dictionary<string, object> parameters = [];

    ////ClaimTypeOption claimTypeOption = property.ClaimTypeOption(claimTypeOptions); //viewModel.ClaimTypeOptions);

    //// if (claimTypeOption.InputType != null)
    //// {
    ////   parameters.Add("type", claimTypeOption.InputType);
    //// }
    //// if (claimTypeOption.Pattern != null)
    //// {
    ////   parameters.Add("pattern", claimTypeOption.Pattern);
    //// }

    ////if (!string.IsNullOrEmpty(claimTypeOption.InputType))
    ////{
    ////  parameters.Add("type", claimTypeOption.InputType);
    ////}
    ////else
    ////{
    ////  parameters.AddIfNotEmpty("type", property.InputType);
    ////}

    parameters.AddIfNotEmpty("type", property.InputType);

    if (property.DataType == UserProfileProperty.DataTypes.Date)
    {
      parameters.AddIfNotEmpty("type", "date");
    }

    if (property.DataType == UserProfileProperty.DataTypes.Datetime)
    {
      parameters.AddIfNotEmpty("type", "datetime-local");
    }

    if (property.DataType == UserProfileProperty.DataTypes.Multiline)
    {
      parameters.Add("rows", Math.Ceiling((property.MaxLength ?? PROFILE_VALUE_MAX_LENGTH) / TEXTAREA_AVERAGE_CHARS_PER_LINE));
    }

    if (property.DataType == UserProfileProperty.DataTypes.Checkbox)
    {
      parameters.Add("class", "ToggleSwitch");
    }

    parameters.AddIfNotEmpty("required", property.IsRequired);
    parameters.Add("maxlength", property.MaxLength == null || property.MaxLength == 0 ? PROFILE_VALUE_MAX_LENGTH : property.MaxLength);
    parameters.AddIfNotEmpty("pattern", property.ValidationExpression);

    return parameters;
  }

  private static void AddIfNotEmpty(this IDictionary<string, object> dictionary, string key, Boolean value)
  {
    if (value)
    {
      dictionary.TryAdd(key, value);
    }
  }

  private static void AddIfNotEmpty(this IDictionary<string, object> dictionary, string key, object value)
  {
    if (value != null)
    {
      dictionary.TryAdd(key, value);
    }
  }

  //private static void AddIfNotEmpty<TKey, TValue>(this IDictionary<TKey, TValue> dictionary, TKey key, TValue value)
  //{
  //  // Type testing with pattern matching for integer datatypes
  //  if ((object)value is int outputIntValue) 
  //  {
  //    if (outputIntValue > 0)
  //    {
  //      dictionary.TryAdd(key, value);
  //    }
  //  }
  //  else if ((object)value is Boolean outputBooleanValue)
  //  {
  //    if (outputBooleanValue)
  //    {
  //      dictionary.TryAdd(key, value);
  //    }
  //  }
  //  else
  //  {
  //    if ((object)value != null)
  //      dictionary.TryAdd(key, value);
  //  }
  //}

}
