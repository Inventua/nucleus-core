using System.Collections.Generic;
using Microsoft.AspNetCore.Html;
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
    ClientResources pageResources = (ClientResources)htmlHelper.ViewContext.HttpContext.GetClientResources(); 

    if (!pageResources.AllowedSources.ContainsKey(url))
    {
      pageResources.AllowedSources.Add(url, new()
      {
        Type = type,
        Url = url
      });
    }

    return new HtmlContentBuilder();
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
    foreach (string url in sourceUrls)
    {
      htmlHelper.AddAllowedSource(type, url);
    }

    return new HtmlContentBuilder();
  }
}