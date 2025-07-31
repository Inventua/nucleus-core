using Nucleus.Abstractions.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Logging;

namespace Nucleus.Modules.Account;

public static class UserProfilePropertyExtensions
{
  internal static void Validate<TViewModel>(this TViewModel viewModel, ModelStateDictionary modelState, ILogger logger)
    where TViewModel : ViewModels.IUserProfileViewModel
  {
    foreach (var item in viewModel.User.Profile.Select((value, index) => new { Property = value, Index = index }))
    {
      if (item.Property.UserProfileProperty.IsRequired && string.IsNullOrEmpty(item.Property.Value))
      {
        if (item.Property.UserProfileProperty.DataType == UserProfileProperty.DataTypes.List)
        {
          // If the property is a list, is required and is not a valid list, user can't select a value.
        }
        else
        {
          modelState.AddModelError<TViewModel>(model => model.User.Profile[item.Index].Value, $"{item.Property.UserProfileProperty.Name} is required.");
        }
      }
      else
      {
        switch (item.Property.UserProfileProperty.DataType)
        {
          case UserProfileProperty.DataTypes.Text:
          case UserProfileProperty.DataTypes.Multiline:
            break;

          case UserProfileProperty.DataTypes.Date:
            // Invalid date/datetime inputs should be filtered by the browser and should not hit these errors at all.
            // https://html.spec.whatwg.org/multipage/input.html#date-state-(type=date)
            if (!string.IsNullOrEmpty(item.Property.Value) && !DateOnly.TryParse(item.Property.Value, out _))
            {
              modelState.AddModelError<TViewModel>(model => model.User.Profile[item.Index], $"{item.Property.UserProfileProperty.Name} must be a date.");
            }
            break;

          case UserProfileProperty.DataTypes.Datetime:
            if (!string.IsNullOrEmpty(item.Property.Value) && !DateTime.TryParse(item.Property.Value, out _))
            {
              modelState.AddModelError<TViewModel>(model => model.User.Profile[item.Index], $"{item.Property.UserProfileProperty.Name} must be a datetime.");
            }
            break;

          case UserProfileProperty.DataTypes.List:
            break;

          case UserProfileProperty.DataTypes.Checkbox:
            break;

          case UserProfileProperty.DataTypes.Integer:
            if (item.Property.UserProfileProperty.IsRequired && !int.TryParse(item.Property.Value, out _))
            {
              modelState.AddModelError<TViewModel>(model => model.User.Profile[item.Index], $"{item.Property.UserProfileProperty.Name} must be an integer.");
            }
            break;
        }

        if (!string.IsNullOrEmpty(item.Property.Value))
        {
          if (item.Property.UserProfileProperty.MaxLength > 0 && item.Property.Value.Length > item.Property.UserProfileProperty.MaxLength)
          {
            modelState.AddModelError<TViewModel>(model => model.User.Profile[item.Index], $"{item.Property.UserProfileProperty.Name} no more than {item.Property.UserProfileProperty.MaxLength} characters.");
          }

          if (!string.IsNullOrEmpty(item.Property.UserProfileProperty.ValidationExpression))
          {
            try
            {
              // Wrap the validation expression with ^(?: and )$ to ensure it matches the entire string. This is to make 
              // it consistent with the HTML input element pattern attribute.
              string expression = $"^(?:{item.Property.UserProfileProperty.ValidationExpression})$";
              if (!System.Text.RegularExpressions.Regex.IsMatch(item.Property.Value, expression))
              {
                modelState.AddModelError<TViewModel>(model => model.User.Profile[item.Index], $"The format of {item.Property.UserProfileProperty.Name} is not valid.");
              }

            }
            catch (Exception ex)
            {
              logger.LogError(ex, "The validation regular expression for '{property}' is invalid.", item.Property.UserProfileProperty.Name);
            }
          }
        }
      }
    }
  }

  //// Moved to UserProfileSettingsControlHtmlHelper in ViewFeatures
  ////  private const int PROFILE_VALUE_MAX_LENGTH = 512;
  ////  private const decimal TEXTAREA_AVERAGE_CHARS_PER_LINE = 80;

  ////  /// <summary>
  ////  /// Extension to dynamically create attributes for input controls for user profile properties.
  ////  /// </summary>
  ////  /// <param name="property"></param>
  ////  /// <returns></returns>
  ////  public static Dictionary<string, object> PrepareParameters(this UserProfileProperty property) //, ViewModels.UserProfile viewModel)
  ////  {
  ////    Dictionary<string, object> parameters = [];

  ////    parameters.AddIfNotEmpty("type", property.InputType);

  ////    switch (property.DataType)
  ////    {
  ////      case UserProfileProperty.DataTypes.Date:
  ////        parameters.AddIfNotEmpty("type", "date");
  ////        break;
  ////      case UserProfileProperty.DataTypes.Datetime:
  ////        parameters.AddIfNotEmpty("type", "datetime-local");
  ////        break;
  ////      case UserProfileProperty.DataTypes.Multiline:
  ////        parameters.Add("rows", Math.Ceiling((property.MaxLength ?? PROFILE_VALUE_MAX_LENGTH) / TEXTAREA_AVERAGE_CHARS_PER_LINE));
  ////        break;
  ////      case UserProfileProperty.DataTypes.Checkbox:
  ////        parameters.Add("class", "ToggleSwitch");
  ////        break;
  ////    }

  ////    parameters.AddIfNotEmpty("required", property.IsRequired);
  ////    parameters.Add("maxlength", property.MaxLength == null || property.MaxLength == 0 ? PROFILE_VALUE_MAX_LENGTH : property.MaxLength);
  ////    parameters.AddIfNotEmpty("pattern", property.ValidationExpression);

  ////    return parameters;
  ////  }

  ////  private static void AddIfNotEmpty(this IDictionary<string, object> dictionary, string key, Boolean value)
  ////  {
  ////    if (value)
  ////    {
  ////      dictionary.TryAdd(key, value);
  ////    }
  ////  }

  ////  private static void AddIfNotEmpty(this IDictionary<string, object> dictionary, string key, object value)
  ////  {
  ////    if (value != null)
  ////    {
  ////      dictionary.TryAdd(key, value);
  ////    }
  ////  }
}
