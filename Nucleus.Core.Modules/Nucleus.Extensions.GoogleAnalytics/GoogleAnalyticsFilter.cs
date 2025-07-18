using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions.Authorization;
using Nucleus.ViewFeatures;
using Nucleus.ViewFeatures.HtmlHelpers;

namespace Nucleus.Extensions.GoogleAnalytics;

public class GoogleAnalyticsFilter : Microsoft.AspNetCore.Mvc.Filters.IAsyncResultFilter
{
  private HtmlHelper HtmlHelper { get; }
  private IUrlHelperFactory UrlHelperFactory { get; }
  private Context Context { get; }

  public GoogleAnalyticsFilter(IUrlHelperFactory urlHelperFactory, Context context)
  {
    this.UrlHelperFactory = urlHelperFactory;
    this.Context = context;
  }

  public async Task OnResultExecutionAsync(ResultExecutingContext executingContext, ResultExecutionDelegate next)
  {
    if (this.Context.Site != null)
    {
      ViewResult result = executingContext.Result as ViewResult;

      // Only render the Google Analytics scripts when a page is requested (not when rendering admin views, partial renders, or other resources).
      if (result != null && result.Model != null && result.Model is Nucleus.ViewFeatures.ViewModels.Layout)
      {
        if (this.Context.Site.SiteSettings.TryGetValue(Controllers.GoogleAnalyticsController.SETTING_ANALYTICS_ID, out string googleAnalyticsId))
        {
          if (!this.Context.Site.SiteSettings.TryGetValue(Controllers.GoogleAnalyticsController.SETTING_EXCLUDE_ADMINISTRATORS, out Boolean excludeAdmins))
          {
            excludeAdmins = true; // default to excluding administrators
          }

          // if configured, only render Google Analytics for non-admin users (IsSiteAdmin returns true for both site admins and system admins)
          if (!String.IsNullOrEmpty(googleAnalyticsId) && (!excludeAdmins || !executingContext.HttpContext.User.IsSiteAdmin(this.Context.Site)))
          {
            IUrlHelper urlHelper = this.UrlHelperFactory.GetUrlHelper(executingContext);

            // Render the analytics initialization script (RenderGoogleAnalyticsScript action) 
            AddScriptHtmlHelper.AddScript(executingContext.HttpContext, urlHelper.NucleusAction("RenderGoogleAnalyticsScript", "GoogleAnalytics", "GoogleAnalytics", new { nonce = executingContext.HttpContext.Nonce() }), false, 1001);

            // add the Google Analytics script.
            AddScriptHtmlHelper.AddScript(executingContext.HttpContext, $"https://www.googletagmanager.com/gtag/js?id={googleAnalyticsId}", true, 1000);

            // add content-security-policy rules to allow Google Analytics
            // https://developers.google.com/tag-platform/security/guides/csp
            AddAllowedSourceHtmlHelper.AddAllowedSources(executingContext.HttpContext, Abstractions.Models.ClientResources.AllowedSource.AllowedSourceTypes.ImgSrc, ["https://www.google.com/", "https://www.googletagmanager.com", "https://*.google-analytics.com", "https://*.analytics.google.com"]);
            AddAllowedSourceHtmlHelper.AddAllowedSources(executingContext.HttpContext, Abstractions.Models.ClientResources.AllowedSource.AllowedSourceTypes.ConnectSrc, [ "https://*.google.com/", "https://*.googletagmanager.com", "*.g.doubleclick.net", "https://*.google-analytics.com", "https://*.analytics.google.com", "https://pagead2.googlesyndication.com"]);
            AddAllowedSourceHtmlHelper.AddAllowedSources(executingContext.HttpContext, Abstractions.Models.ClientResources.AllowedSource.AllowedSourceTypes.FrameSrc, ["https://www.googletagmanager.com", "https://td.doubleclick.net"]);
          }
        }
      }
    }

    await next();
  }
}
