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

  // country-specific Google domains (for content-security-policy rules), from https://www.google.com/supported_domains
  private static readonly string[] GOOGLE_COUNTRY_SPECIFIC_DOMAINS = [
    "https://*.google.com", "https://*.google.ad", "https://*.google.ae", "https://*.google.com.af", "https://*.google.com.ag",
    "https://*.google.al", "https://*.google.am", "https://*.google.co.ao", "https://*.google.com.ar", "https://*.google.as",
    "https://*.google.at", "https://*.google.com.au", "https://*.google.az", "https://*.google.ba", "https://*.google.com.bd",
    "https://*.google.be", "https://*.google.bf", "https://*.google.bg", "https://*.google.com.bh", "https://*.google.bi",
    "https://*.google.bj", "https://*.google.com.bn", "https://*.google.com.bo", "https://*.google.com.br", "https://*.google.bs",
    "https://*.google.bt", "https://*.google.co.bw", "https://*.google.by", "https://*.google.com.bz", "https://*.google.ca",
    "https://*.google.cd", "https://*.google.cf", "https://*.google.cg", "https://*.google.ch", "https://*.google.ci",
    "https://*.google.co.ck", "https://*.google.cl", "https://*.google.cm", "https://*.google.cn", "https://*.google.com.co",
    "https://*.google.co.cr", "https://*.google.com.cu", "https://*.google.cv", "https://*.google.com.cy", "https://*.google.cz",
    "https://*.google.de", "https://*.google.dj", "https://*.google.dk", "https://*.google.dm", "https://*.google.com.do",
    "https://*.google.dz", "https://*.google.com.ec", "https://*.google.ee", "https://*.google.com.eg", "https://*.google.es",
    "https://*.google.com.et", "https://*.google.fi", "https://*.google.com.fj", "https://*.google.fm", "https://*.google.fr",
    "https://*.google.ga", "https://*.google.ge", "https://*.google.gg", "https://*.google.com.gh", "https://*.google.com.gi",
    "https://*.google.gl", "https://*.google.gm", "https://*.google.gr", "https://*.google.com.gt", "https://*.google.gy",
    "https://*.google.com.hk", "https://*.google.hn", "https://*.google.hr", "https://*.google.ht", "https://*.google.hu",
    "https://*.google.co.id", "https://*.google.ie", "https://*.google.co.il", "https://*.google.im", "https://*.google.co.in",
    "https://*.google.iq", "https://*.google.is", "https://*.google.it", "https://*.google.je", "https://*.google.com.jm",
    "https://*.google.jo", "https://*.google.co.jp", "https://*.google.co.ke", "https://*.google.com.kh", "https://*.google.ki",
    "https://*.google.kg", "https://*.google.co.kr", "https://*.google.com.kw", "https://*.google.kz", "https://*.google.la",
    "https://*.google.com.lb", "https://*.google.li", "https://*.google.lk", "https://*.google.co.ls", "https://*.google.lt",
    "https://*.google.lu", "https://*.google.lv", "https://*.google.com.ly", "https://*.google.co.ma", "https://*.google.md",
    "https://*.google.me", "https://*.google.mg", "https://*.google.mk", "https://*.google.ml", "https://*.google.com.mm",
    "https://*.google.mn", "https://*.google.com.mt", "https://*.google.mu", "https://*.google.mv", "https://*.google.mw",
    "https://*.google.com.mx", "https://*.google.com.my", "https://*.google.co.mz", "https://*.google.com.na", "https://*.google.com.ng",
    "https://*.google.com.ni", "https://*.google.ne", "https://*.google.nl", "https://*.google.no", "https://*.google.com.np",
    "https://*.google.nr", "https://*.google.nu", "https://*.google.co.nz", "https://*.google.com.om", "https://*.google.com.pa",
    "https://*.google.com.pe", "https://*.google.com.pg", "https://*.google.com.ph", "https://*.google.com.pk", "https://*.google.pl",
    "https://*.google.pn", "https://*.google.com.pr", "https://*.google.ps", "https://*.google.pt", "https://*.google.com.py",
    "https://*.google.com.qa", "https://*.google.ro", "https://*.google.ru", "https://*.google.rw", "https://*.google.com.sa",
    "https://*.google.com.sb", "https://*.google.sc", "https://*.google.se", "https://*.google.com.sg", "https://*.google.sh",
    "https://*.google.si", "https://*.google.sk", "https://*.google.com.sl", "https://*.google.sn", "https://*.google.so",
    "https://*.google.sm", "https://*.google.sr", "https://*.google.st", "https://*.google.com.sv", "https://*.google.td",
    "https://*.google.tg", "https://*.google.co.th", "https://*.google.com.tj", "https://*.google.tl", "https://*.google.tm",
    "https://*.google.tn", "https://*.google.to", "https://*.google.com.tr", "https://*.google.tt", "https://*.google.com.tw",
    "https://*.google.co.tz", "https://*.google.com.ua", "https://*.google.co.ug", "https://*.google.co.uk", "https://*.google.com.uy",
    "https://*.google.co.uz", "https://*.google.com.vc", "https://*.google.co.ve", "https://*.google.co.vi", "https://*.google.com.vn",
    "https://*.google.vu", "https://*.google.ws", "https://*.google.rs", "https://*.google.co.za", "https://*.google.co.zm",
    "https://*.google.co.zw", "https://*.google.cat"
  ];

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
            AddAllowedSourceHtmlHelper.AddAllowedSources(executingContext.HttpContext, Abstractions.Models.ClientResources.AllowedSource.AllowedSourceTypes.ImgSrc, ["https://www.google.com", "https://www.googletagmanager.com", "https://*.google-analytics.com", "https://*.analytics.google.com"]);

            AddAllowedSourceHtmlHelper.AddAllowedSources(executingContext.HttpContext, Abstractions.Models.ClientResources.AllowedSource.AllowedSourceTypes.ConnectSrc, ["https://www.google.com", "https://*.google.com", "https://*.googletagmanager.com", "ad.doubleclick.net", "*.g.doubleclick.net", "https://*.google-analytics.com", "https://*.analytics.google.com", "https://pagead2.googlesyndication.com", "https://www.googleadservices.com"]);
            AddAllowedSourceHtmlHelper.AddAllowedSources(executingContext.HttpContext, Abstractions.Models.ClientResources.AllowedSource.AllowedSourceTypes.ConnectSrc, GOOGLE_COUNTRY_SPECIFIC_DOMAINS);

            AddAllowedSourceHtmlHelper.AddAllowedSources(executingContext.HttpContext, Abstractions.Models.ClientResources.AllowedSource.AllowedSourceTypes.FrameSrc, ["https://www.googletagmanager.com", "https://td.doubleclick.net"]);
          }
        }
      }
    }

    await next();
  }
}
