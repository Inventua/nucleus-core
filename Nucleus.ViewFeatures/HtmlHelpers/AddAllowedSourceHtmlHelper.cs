using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nucleus.Abstractions.Models.ClientResources;
using Nucleus.Extensions;

namespace Nucleus.ViewFeatures.HtmlHelpers;

/// <summary>
/// Html helper used to add allowed sources. Allowed sources are added to the content security policy.
/// </summary>
public static class AddAllowedSourceHtmlHelper
{
  /// <summary>
  /// Add an allowed resource source. Allowed sources are used to configure the Content Security Policy (CSP) for 
  /// the page.
  /// </summary>
  /// <param name="htmlHelper"></param>
  /// <param name="type"></param>
  /// <param name="url"></param>
  /// <returns></returns>
  public static IHtmlContent AddAllowedSource(this IHtmlHelper htmlHelper, AllowedSource.AllowedSourceTypes type, string url)
  {
    return htmlHelper.ViewContext.HttpContext.AddAllowedSource(type, url);
  }

  /// <summary>
  /// Add multiple allowed resource sources. Allowed sources are used to configure the Content Security Policy (CSP) for 
  /// the page.
  /// </summary>
  /// <param name="htmlHelper"></param>
  /// <param name="type"></param>
  /// <param name="sourceUrls"></param>
  /// <returns></returns>
  public static IHtmlContent AddAllowedSources(this IHtmlHelper htmlHelper, AllowedSource.AllowedSourceTypes type, IEnumerable<string> sourceUrls)
  {
    return htmlHelper.ViewContext.HttpContext.AddAllowedSources(type, sourceUrls);
  }

  /// <summary>
  /// Add multiple allowed resource sources. Allowed sources are used to configure the Content Security Policy (CSP) for 
  /// the page.
  /// </summary>
  /// <param name="context"></param>
  /// <param name="type"></param>
  /// <param name="sourceUrls"></param>
  /// <remarks>
  /// This overload is intended for use by extensions which need to add allowed sources from code other than a view.  
  /// </remarks>
  public static IHtmlContent AddAllowedSources(this HttpContext context, AllowedSource.AllowedSourceTypes type, IEnumerable<string> sourceUrls)
  {
    foreach (string url in sourceUrls)
    {
      context.AddAllowedSource(type, url);
    }

    return new HtmlContentBuilder();
  }

  /// <summary>
  /// Add an allowed resource source. Allowed sources are used to configure the Content Security Policy (CSP) for 
  /// the page.
  /// </summary>
  /// <param name="context"></param>
  /// <param name="type"></param>
  /// <param name="url"></param>
  /// <remarks>
  /// This overload is intended for use by extensions which need to add allowed sources from code other than a view.  
  /// </remarks>
  public static IHtmlContent AddAllowedSource(this HttpContext context, AllowedSource.AllowedSourceTypes type, string url)
  {
    ClientResources pageResources = (ClientResources)context.GetClientResources();

    string key = $"{type}:{url}";
    if (!pageResources.AllowedSources.ContainsKey(key))
    {
      pageResources.AllowedSources.Add(key, new()
      {
        Type = type,
        Url = url
      });
    }

    return new HtmlContentBuilder();
  }


}