using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Nucleus.Abstractions.Models;
using static Nucleus.ViewFeatures.TagHelpers.SettingsControlTagHelper;

namespace Nucleus.ViewFeatures.HtmlHelpers;

/// <summary>
/// Html helper for rendering user profile settings controls.
/// </summary>
/// <internal>This Html helper is used by the Account module and the users control panel and is not intended for use by other extensions.</internal>
public static class UserProfileSettingsControlHtmlHelper
{
  private const int PROFILE_VALUE_MAX_LENGTH = 512;
  private const decimal TEXTAREA_AVERAGE_CHARS_PER_LINE = 80;

  /// <summary>
  /// Creates a user profile settings control for a given user profile value, with specified render mode and HTML attributes.
  /// </summary>
  /// <param name="html"></param>
  /// <param name="expression"></param>
  /// <param name="list"></param>
  /// <param name="renderMode"></param>
  /// <param name="htmlAttributes"></param>
  /// <returns></returns>
  /// <internal>This Html helper is used by the Account module and the users control panel and is not intended for use by other extensions.</internal>
  public static IHtmlContent UserProfileSettingsControl<TModel, TProperty>(this IHtmlHelper<TModel> html, Expression<Func<TModel, TProperty>> expression, Nucleus.Abstractions.Models.List list, Nucleus.ViewFeatures.TagHelpers.SettingsControlTagHelper.RenderModes renderMode, object htmlAttributes = null)
    where TProperty : UserProfileValue
  {
    TagBuilder builder = new("div");
    TagBuilder labelBuilder = new("label");
    TagBuilder labelSpanBuilder = new("span");

    ModelExpressionProvider provider = html.ViewContext.HttpContext.RequestServices.GetService<ModelExpressionProvider>();
    ModelExpression modelExpression = provider.CreateModelExpression(html.ViewData, expression);
    UserProfileValue value = modelExpression.Model as UserProfileValue;

    builder.Attributes.Add("class", "settings-control");

    if (!String.IsNullOrEmpty(value.UserProfileProperty.HelpText))
    {
      builder.Attributes["title"] = value.UserProfileProperty.HelpText;
    }

    builder.InnerHtml.AppendHtml(html.HiddenFor(GetIdExpression(expression)));

    labelSpanBuilder.InnerHtml.Append(value.UserProfileProperty.Name);

    IHtmlContent content = BuildControl(html, GetValueExpression(expression), value, list, MergeAttributes(htmlAttributes, PrepareParameters(value.UserProfileProperty)));

    switch (renderMode)
    {
      case RenderModes.LabelFirst:
        labelBuilder.InnerHtml.AppendHtml(labelSpanBuilder);
        labelBuilder.InnerHtml.AppendHtml(content);
        break;

      case RenderModes.LabelLast:
        labelBuilder.InnerHtml.AppendHtml(content);
        labelBuilder.InnerHtml.AppendHtml(labelSpanBuilder);
        break;
    }

    builder.InnerHtml.AppendHtml(labelBuilder);

    return builder;
  }

  /// <summary>
  /// Returns an expression that retrieves the Id of the UserProfileProperty.
  /// </summary>
  /// <typeparam name="TModel"></typeparam>
  /// <typeparam name="TProperty"></typeparam>
  /// <param name="expression"></param>
  /// <returns></returns>
  private static Expression<Func<TModel, Guid>> GetIdExpression<TModel, TProperty>(Expression<Func<TModel, TProperty>> expression)
  {
    MemberExpression getUserProfilePropertyExpression = Expression.PropertyOrField(expression.Body, "UserProfileProperty");
    MemberExpression getIdExpression = Expression.PropertyOrField(getUserProfilePropertyExpression, "Id");

    return Expression.Lambda<Func<TModel, Guid>>(getIdExpression, expression.Parameters); 
  }

  /// <summary>
  /// Returns an expression that retrieves the Value of the UserProfileValue.
  /// </summary>
  /// <typeparam name="TModel"></typeparam>
  /// <typeparam name="TProperty"></typeparam>
  /// <param name="expression"></param>
  /// <returns></returns>
  private static Expression<Func<TModel, String>> GetValueExpression<TModel, TProperty>(Expression<Func<TModel, TProperty>> expression)
  {
    MemberExpression getValueExpression = Expression.PropertyOrField(expression.Body, "Value");
    return Expression.Lambda<Func<TModel, String>>(getValueExpression, expression.Parameters);
  }

  /// <summary>
  /// Builds the control for the user profile value based on its data type and other properties.
  /// </summary>
  /// <typeparam name="TModel"></typeparam>
  /// <param name="html"></param>
  /// <param name="expression"></param>
  /// <param name="value"></param>
  /// <param name="list"></param>
  /// <param name="htmlAttributes"></param>
  /// <returns></returns>
  private static IHtmlContent BuildControl<TModel>(IHtmlHelper<TModel> html, Expression<Func<TModel, String>> expression, UserProfileValue value, Nucleus.Abstractions.Models.List list, object htmlAttributes)
  {
    // Use the expression to build the control based on the data type.
    switch (value.UserProfileProperty.DataType)
    {
      case UserProfileProperty.DataTypes.List:
        if (list == null)
        {          
          // If the list is null, return an empty dropdown list.
          return html.DropDownListFor(expression, new SelectList(new List<string>()), htmlAttributes);          
        }
        return html.DropDownListFor(expression, new SelectList(list.Items, "Id", "Name", value.Value), value.UserProfileProperty.IsRequired ? null : "(not selected)", htmlAttributes);

      case UserProfileProperty.DataTypes.Checkbox:
        if (!Boolean.TryParse(value.Value, out bool isChecked))
        {
          isChecked = false;
        }
        return html.CheckBox(html.NameFor(expression), isChecked, htmlAttributes);

      case UserProfileProperty.DataTypes.Multiline:
        return html.TextAreaFor(expression, htmlAttributes);

      default:
        return html.TextBoxFor(expression, htmlAttributes);
    }
  }

  /// <summary>
  /// Merges the passed-in HTML attributes with the generated parameters for the user profile property control.
  /// </summary>
  /// <param name="htmlAttributes"></param>
  /// <param name="parameters"></param>
  /// <returns></returns>
  /// <remarks>
  /// Passed-in htmlAttributes take precedence except for CLASS which is concatenated if present in both.
  /// </remarks>
  private static Dictionary<string, object> MergeAttributes(object htmlAttributes, Dictionary<string, object> parameters)
  {
    Dictionary<string, object> result = new(StringComparer.OrdinalIgnoreCase);

    // passed-in htmlAttributes take precedence.
    if (htmlAttributes != null)
    {
      IDictionary<string, object> htmlAttributesDictionary = HtmlHelper.AnonymousObjectToHtmlAttributes(htmlAttributes);
      foreach (KeyValuePair<string, object> attribute in htmlAttributesDictionary)
      {
        result.Add(attribute.Key, attribute.Value);
      }
    }

    foreach (KeyValuePair<string, object> parameter in parameters)
    {
      if (result.ContainsKey(parameter.Key))
      {
        if (parameter.Key.Equals("class", StringComparison.OrdinalIgnoreCase))
        {
          // If the key is "class", we append the new class to the existing one.
          result[parameter.Key] += " " + parameter.Value;
        }
        // If the key exists in the passed-in htmlAttributes, keep the value from htmlAttributes.
      }
      else
      {
        // If the key does not exist, we add it.
        result.Add(parameter.Key, parameter.Value);
      }
    }

    return result;
  }

  /// <summary>
  /// Create attributes for input controls for user profile properties based on profile property settings.
  /// </summary>
  /// <param name="property"></param>
  /// <returns></returns>
  private static Dictionary<string, object> PrepareParameters(UserProfileProperty property)
  {
    Dictionary<string, object> parameters = new(StringComparer.OrdinalIgnoreCase);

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

    parameters.AddIfTrue("required", property.IsRequired);
    parameters.Add("maxlength", property.MaxLength == null || property.MaxLength == 0 ? PROFILE_VALUE_MAX_LENGTH : property.MaxLength);
    parameters.AddIfNotEmpty("pattern", property.ValidationExpression);

    return parameters;
  }

  private static void AddIfTrue(this IDictionary<string, object> dictionary, string key, Boolean value)
  {
    if (value)
    {
      dictionary.TryAdd(key, value);
    }
  }

  private static void AddIfNotEmpty(this IDictionary<string, object> dictionary, string key, string value)
  {
    if (!string.IsNullOrEmpty(value))
    {
      dictionary.TryAdd(key, value);
    }
  }

}