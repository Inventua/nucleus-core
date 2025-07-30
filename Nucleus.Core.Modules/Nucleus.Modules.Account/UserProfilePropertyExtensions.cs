// THIS FILE IS NOT IN USE
using Nucleus.Abstractions.Models;
using System;
using System.Collections.Generic;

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

    parameters.AddIfNotEmpty("type", property.InputType);

    switch (property.DataType)
    {
      case UserProfileProperty.DataTypes.Date:
        parameters.AddIfNotEmpty("type", "date");
        break;
      case UserProfileProperty.DataTypes.Datetime:
        parameters.AddIfNotEmpty("type", "datetime-local");
        break;
      case UserProfileProperty.DataTypes.Multiline:
        parameters.Add("rows", Math.Ceiling((property.MaxLength ?? PROFILE_VALUE_MAX_LENGTH) / TEXTAREA_AVERAGE_CHARS_PER_LINE));
        break;
      case UserProfileProperty.DataTypes.Checkbox:
        parameters.Add("class", "ToggleSwitch");
        break;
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
}
