using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Configuration;
using Nucleus.Extensions;
using Nucleus.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Nucleus.Core.Layout;

/// <summary>
/// Middleware which provides support for page routing.  
/// Pages can have multiple routes (urls), with any values except for the reserved list of routes in KNOWN_NON_PAGE_PATHS. This 
/// class matches the request Url to a site and page, and sets the Nucleus context.Site and context.Page properties to those 
/// which match the http request.  
/// </summary>
/// <remarks>
/// For API and troubleshooting purposes, a route with a "pageid" querystring value can be specified.  In this case the 
/// page is selected by Id.  A pageId querystring value takes precendence over the route (request path) for the purposes 
/// of page selection.
/// </remarks>
public class PageRoutingMiddleware : IMiddleware
{
  private IPageManager PageManager { get; }
  private IUserManager UserManager { get; }
  private ISiteManager SiteManager { get; }

  private IFileSystemManager FileSystemManager { get; }

  private ILogger<PageRoutingMiddleware> Logger { get; }

  private ICacheManager CacheManager { get; }

  private IOptions<HealthCheckOptions> HealthCheckOptions { get; }
  private IOptions<SecurityHeaderOptions> SecurityHeaderOptions { get; }

  private static DateTime? LastWarningDate { get; set; }

  private static readonly string[] KNOWN_NON_PAGE_PATHS =
  [
    Nucleus.Abstractions.RoutingConstants.API_ROUTE_PATH_PREFIX,
    Nucleus.Abstractions.RoutingConstants.EXTENSIONS_ROUTE_PATH_PREFIX,
    Nucleus.Abstractions.RoutingConstants.SITEMAP_ROUTE_PATH,
    Nucleus.Abstractions.RoutingConstants.FILES_ROUTE_PATH_PREFIX
  ];

  public PageRoutingMiddleware(IPageManager pageManager, ISiteManager siteManager, IUserManager userManager, IFileSystemManager fileSystemManager, ICacheManager cacheManager, IOptions<HealthCheckOptions> healthCheckOptions, IOptions<SecurityHeaderOptions> securityHeaderOptions, ILogger<PageRoutingMiddleware> logger)
  {
    this.PageManager = pageManager;
    this.SiteManager = siteManager;
    this.UserManager = userManager;
    this.FileSystemManager = fileSystemManager;
    this.CacheManager = cacheManager;

    this.HealthCheckOptions = healthCheckOptions;
    this.SecurityHeaderOptions = securityHeaderOptions;

    this.Logger = logger;
  }

  /// <summary>
  /// Handles an incoming request by matching the request local path to a page, or if the request contains a "pageid" query string value, 
  /// use that value to match a page by Id.  This method sets the Nucleus context (module, page and site) for the requested page.
  /// </summary>
  /// <param name="context"></param>
  /// <param name="next"></param>
  /// <returns></returns>
  public async Task InvokeAsync(HttpContext context, RequestDelegate next)
  {
    Context nucleusContext = context.RequestServices.GetService<Context>();
    Application nucleusApplication = context.RequestServices.GetService<Application>();

    // if a pageId is specified, use that to get the page and site
    if (Guid.TryParse(context.Request.Query["pageid"], out Guid pageId) && pageId != Guid.Empty)
    {
      Logger.LogTrace("Request for page id '{pageid}'.", pageId);
      nucleusContext.Set(await this.PageManager.Get(pageId));

      if (nucleusContext.Page != null)
      {
        if (nucleusContext.Page.Disabled)
        {
          Logger.LogTrace("Page id '{pageid}' is disabled.", pageId);
          nucleusContext.Set((Page)null);
        }
        else
        {
          Logger.LogTrace("Page id '{pageid}' found.", pageId);
          nucleusContext.Set(await this.SiteManager.Get(nucleusContext.Page));
        }

        if (!nucleusContext.Site.Disabled)
        {
          // When HandleLinkType returns false, it means we should not continue because we are redirecting to another page
          if (!await HandleLinkType(context, nucleusContext))
          {
            return;
          }
        }
      }
      else
      {
        Logger.LogTrace("Page id '{pageid}' not found.", pageId);

        // if an admin visits a page and then deletes it, the deleted page is the "current" page, and
        // nucleusContext.Page will be null. We try to set the site in this case, so that the 
        // authentication system has a site and can figure out the auth cookie name
        nucleusContext.Set(await DetectSite(context, nucleusApplication.IsInstalled));
      }
    }
    else
    {
      // detect site by host and pathbase
      nucleusContext.Set(await DetectSite(context, nucleusApplication.IsInstalled));

      if (nucleusContext.Site != null && !nucleusContext.Site.Disabled)
      {
        Logger.LogTrace("Using site '{siteid}'.", nucleusContext.Site.Id);
        string requestedPath = System.Web.HttpUtility.UrlDecode(context.Request.Path);

        SiteAlias alias = nucleusContext.Site.Aliases
          .Where(alias => alias.Alias == context.Request.Host.Value + context.Request.PathBase)
          .FirstOrDefault();

        if (nucleusContext.Site.Aliases.Count > 1 && nucleusContext.Site.DefaultSiteAlias != null && alias != null && !nucleusContext.Site.DefaultSiteAlias.Alias.Equals(alias.Alias, StringComparison.OrdinalIgnoreCase))
        {
          // requested url does not match the site's primary alias
          if (alias.MappingAction == SiteAlias.SiteAliasActions.RedirectPrimary )
          {
            if (CanRedirectToPrimary(context.Request.Path))
            { // redirect
              string primaryUrl = $"{context.Request.Scheme}://{nucleusContext.Site.DefaultSiteAlias.Alias}{context.Request.Path}{context.Request.QueryString}";

              Logger.LogInformation("The url used to access site '{siteid}' is not the primary Url. Redirecting to '{url}'.", nucleusContext.Site.Id, primaryUrl);

              context.Response.Redirect(primaryUrl, true);
              return;
            }
            else
            {
              this.Logger.LogTrace("Skipping primary alias redirect for '{url}' because the path is a special path.", context.Request.GetDisplayUrl() );
            }  
          }
        }

        if (!SkipPageDetection(context))
        {
          Logger.LogTrace("Lookup page by path '{path}'.", requestedPath);

          await FindPage(requestedPath, nucleusContext);

          if (nucleusContext.Page == null)
          {
            // if the page was not found, try searching for path & query.  This is to support pages routes which include a query string, which
            // users may have in place to provide for urls from legacy systems like DNN which can have querystring values which identify a page.
            string requestedPathAndQuery = System.Web.HttpUtility.UrlDecode(context.Request.Path + context.Request.QueryString);

            Logger.LogTrace("Lookup page by path '{path}'.", requestedPathAndQuery);

            await FindPage(requestedPathAndQuery, nucleusContext);
          }
        }

        if (nucleusContext.Page != null)
        {
          if (nucleusContext.Page.Disabled)
          {
            Logger.LogTrace("Page id '{pageid}' is disabled.", pageId);
            nucleusContext.Set((Page)null);
          }
          else
          {
            Logger.LogTrace("Page found: '{pageid}'.", nucleusContext.Page.Id);

            // When HandleLinkType returns false, it means we should not continue because we are redirecting to another site
            if (!await HandleLinkType(context, nucleusContext))
            {
              return;
            }
          }
        }
        else
        {
          Logger.LogTrace("Path '{path}' is not a page.", requestedPath);
        }
      }
    }

    if (nucleusContext.Site?.Disabled == true)
    {
      // site is disabled
      Logger.LogTrace("Site '{0}' is disabled.", nucleusContext.Site?.Name);
      context.Response.StatusCode = (int)System.Net.HttpStatusCode.NotFound;
      return;
    }

    if (nucleusContext.Site == null && !SkipSiteDetection(context) && (await this.SiteManager.Count() > 0))
    {
      // we have not matched a site to the request and Nucleus is installed / there is at least one site in the database
      Logger.LogTrace("No site matching the request '{url}' was found.", context.Request);
      context.Response.StatusCode = (int)System.Net.HttpStatusCode.NotFound;
      return;
    }

    await next(context);

    // If the request path did not match a site, and the response is a 404 (so it didn't match a controller route
    // or any other component that can handle the request), redirect to the setup wizard, if Nucleus has not been set up.
    //
    // The criteria for checking whether Nucleus has not been set up is:
    // - The setup/install-log.config file does not exist, or the Extensions folder does not exist (Application.IsInstalled=false),
    //   or there are no sites in the database.
    // - AND there are no system administrator users in the database
    //
    // The calls to SkipSiteDetection and SkipPageDetection check that the request path isn't a known non-page path
    // like favicon.ico, or the setup wizard itself, to prevent redirection for those cases.
    // The check for Path.StartsWithSegments("/" + FolderOptions.RESOURCES_FOLDER) is to prevent redirection of static file requests.
    if (
      context.Response.StatusCode == (int)System.Net.HttpStatusCode.NotFound &&
      nucleusContext.Site == null &&
      !SkipSiteDetection(context) &&
      !SkipPageDetection(context) &&
      !(context.Request.Path.StartsWithSegments("/" + FolderOptions.RESOURCES_FOLDER, StringComparison.OrdinalIgnoreCase)) &&
      (!nucleusApplication.IsInstalled || await this.SiteManager.Count() == 0) &&
      await this.UserManager.CountSystemAdministrators() == 0
    )
    {
      this.Logger?.LogWarning("Nucleus is not installed, redirecting from {path} to setup wizard.", context.Request.Path);
      String relativePath = $"{(String.IsNullOrEmpty(context.Request.PathBase) ? "" : context.Request.PathBase + "/")}Setup/SiteWizard";
      context.Response.Redirect(relativePath);
    }
  }

  private Boolean CanRedirectToPrimary(string path)
  {
    return !IsCspReport(this.SecurityHeaderOptions.Value, path) && !IsHealthCheck(this.HealthCheckOptions.Value, path);
  }

  static internal Boolean IsHealthCheck(HealthCheckOptions healthCheckOptions, string path)
  {
    string[] healthCheckPaths =
    [
      healthCheckOptions.HealthCheckEndPoint,
      healthCheckOptions.LiveCheckEndPoint,
      healthCheckOptions.ReadyCheckEndPoint
    ];

    return healthCheckOptions.Enabled && healthCheckPaths.Contains(path, StringComparer.OrdinalIgnoreCase);      
  }

  static internal Boolean IsCspReport(SecurityHeaderOptions securityHeaderOptions, string path)
  {
    return path.Equals(securityHeaderOptions.ReportUri, StringComparison.OrdinalIgnoreCase);
  }

  /// <summary>
  /// Detect the current site by matching the request host and pathbase to a site alias.
  /// </summary>
  /// <param name="context"></param>
  /// <param name="isInstalled"></param>
  /// <returns></returns>
  private async Task<Site> DetectSite(HttpContext context, Boolean isInstalled)
  {
    Site site = null;

    if (SkipSiteDetection(context) || !isInstalled)
    {
      Logger.LogTrace("Skipped site detection for '{request}'.", context.Request.Path);
      site = null;
    }
    else
    {
      Logger.LogTrace("Matching site by host '{host}' and pathbase '{pathbase}'.", context.Request.Host, context.Request.PathBase);

      site = await this.SiteManager.Get(context.Request.Host.Value, context.Request.PathBase);

      if (site == null)
      {
        Logger.LogTrace("Using default site.");
        site = await this.SiteManager.Get("", "");

        if (site != null)
        {
          if (!LastWarningDate.HasValue || LastWarningDate < DateTime.UtcNow.AddHours(-1))
          {
            // the site alias does not match any sites, and there is only one site in the database (so we are using it)
            Logger.LogWarning("No site matching the site alias '{host}{path}' was found. Using site [{siteid}] '{siteName}'.", context.Request.Host, context.Request.PathBase, site.Id, site.Name);
            LastWarningDate = DateTime.UtcNow;
          }
        }
        else
        {
          // the site alias does not match any sites, and there is more than one site, so we cannot determine the site
          Logger.LogTrace("No site matching the site alias '{host}{path}' was found.", context.Request.Host, context.Request.PathBase);
        }
      }
    }

    return site;
  }

  /// <summary>
  /// Pages can be set up as a link to an Url, file, or other page.  This function handles page link types and returns true if the page 
  /// links to something else (and thus we should skip any further processing).
  /// </summary>
  /// <param name="context"></param>
  /// <returns></returns>
  private async Task<Boolean> HandleLinkType(HttpContext context, Context nucleusContext)
  {
    switch (nucleusContext.Page.LinkType)
    {
      case Page.LinkTypes.Normal:
        return true;

      case Page.LinkTypes.Url:
        if (!String.IsNullOrEmpty(nucleusContext.Page.LinkUrl))
        {
          Logger.LogTrace("Page: '{pageid}' has link type: url.  Redirecting to '{linkUrl}'", nucleusContext.Page.Id, nucleusContext.Page.LinkUrl);
          context.Response.Redirect(nucleusContext.Page.LinkUrl);
          return false;
        }
        else
        {
          Logger.LogTrace("Page: '{pageid}' has link type: Url, but the does not have a LinkPageUrl set.  Treating as a normal page.", nucleusContext.Page.Id);
          break;
        }

      case Page.LinkTypes.Page:
        if (nucleusContext.Page.LinkPageId.HasValue)
        {
          nucleusContext.Set(await this.PageManager.Get(nucleusContext.Page.LinkPageId.Value));
          Logger.LogTrace("Page: '{pageid}' has link type: Page.  Using page id '{linkPageId}'", nucleusContext.Page.Id, nucleusContext.Page.LinkPageId);
        }
        else
        {
          Logger.LogTrace("Page: '{pageid}' has link type: Page, but the does not have a LinkPageId set.  Treating as a normal page.", nucleusContext.Page.Id);
        }
        break;

      case Page.LinkTypes.File:
        if (nucleusContext.Page.LinkFileId.HasValue)
        {
          Nucleus.Abstractions.Models.FileSystem.File file = await this.FileSystemManager.GetFile(nucleusContext.Site, nucleusContext.Page.LinkFileId.Value);
          context.Response.Redirect($"{(String.IsNullOrEmpty(context.Request.PathBase) ? "" : context.Request.PathBase + "/")}/{Nucleus.Abstractions.RoutingConstants.FILES_ROUTE_PATH_PREFIX}/{file.EncodeFileId()}");
          Logger.LogTrace("Page: '{pageid}' has link type: File.  Using file id '{linkFileId}'", nucleusContext.Page.Id, nucleusContext.Page.LinkFileId);
          return false;
        }
        else
        {
          Logger.LogTrace("Page: '{pageid}' has link type: File, but the does not have a LinkFileId set.  Treating as a normal page.", nucleusContext.Page.Id);
        }
        break;
    }

    return true;
  }

  /// <summary>
  /// Find a page for the requested path, populating and reading from the Page Route cache.
  /// </summary>
  /// <param name="requestPath"></param>
  /// <returns></returns>
  /// <remarks>
  /// This function includes logic to partly match the requested path, and set Context.LocalPath to the 
  /// unmatched portion of the path, and also caches partly-matched paths.
  /// </remarks>
  private async Task FindPage(string requestPath, Context nucleusContext)
  {
    string pagePathCacheKey = (nucleusContext.Site.Id.ToString() + "^" + requestPath).ToLower();

    FoundPage found = await this.CacheManager.PageRouteCache().GetAsync(pagePathCacheKey, async pagePathCacheKey =>
    {
      Page page = await this.PageManager.Get(nucleusContext.Site, requestPath);

      if (page != null)
      {
        return new() { Page = page, RequestPath = requestPath, MatchedRoute = GetFoundRoute(page, requestPath) };
      }

      string partPath = requestPath;
      string parameters = "";

      while (nucleusContext.Page == null && !String.IsNullOrEmpty(partPath))
      {
        int lastIndexOfSeparator = partPath.LastIndexOfAny(['/', '&', '?']);
        string nextParameterPart = partPath[(lastIndexOfSeparator + 1)..];
        if (nextParameterPart.Length > 0)
        {
          if (!String.IsNullOrEmpty(parameters))
          {
            parameters = nextParameterPart + "/" + parameters;
          }
          else
          {
            parameters = nextParameterPart;
          }
        }

        partPath = partPath[..lastIndexOfSeparator];

        if (!String.IsNullOrEmpty(partPath))
        {
          page = await this.PageManager.Get(nucleusContext.Site, partPath);
          if (page != null)
          {
            return new() { Page = page, LocalPath = new(parameters), RequestPath = requestPath, MatchedRoute = GetFoundRoute(page, partPath) };
          }
        }
      }

      return null;
    });

    if (found != null)
    {
      nucleusContext.Set(found.Page, found.LocalPath, found.MatchedRoute);
    }
  }

  private static PageRoute GetFoundRoute(Page page, string matchedPath)
  {
    foreach (PageRoute pageRoute in page.Routes.ToArray())
    {
      if (pageRoute.Path.Equals(matchedPath, StringComparison.OrdinalIgnoreCase))
      {
        return pageRoute;
      }
    }

    return page.DefaultPageRoute();
  }

  /// <summary>
  /// Gets whether to skip site detection
  /// </summary>
  /// <returns></returns>
  /// <remarks>
  /// Skip attempt to identify the current site when the http request is for:					
  ///  - The setup wizard.  This is mainly to avoid a database connection error before the wizard can do 
  ///		 configuration checks and report problems to the user.
  ///  - The error controller. If an error occurs trying to read page data for the error page, then it is most likely 
  ///    a database connection error. Suppress the exception so that the error handler (Nucleus.Web.Controllers.Error) 
  ///    can handle the original error and report it as a plain-text error.
  /// </remarks>
  private static Boolean SkipSiteDetection(HttpContext context)
  {
    if (context.Request.Path.Value.StartsWith("/Setup/SiteWizard", StringComparison.OrdinalIgnoreCase))
    {
      return true;
    }

    if (context.Request.Path.Value.StartsWith("/" + Nucleus.Abstractions.RoutingConstants.ERROR_ROUTE_PATH, StringComparison.OrdinalIgnoreCase))
    {
      // We need to detect the site when using the custom error route so that ErrorController has a Context.Site to read
      // the selected error page id from (so return false) - but NOT if there has been a database connection error (so return
      // true to prevent site detection, since we aren't going to be able to read the database)			
      if (context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error is Nucleus.Data.Common.ConnectionException == true)
      {
        return true;
      }
    }

    return false;
  }

  /// <summary>
  /// Gets whether to skip page detection
  /// </summary>
  /// <returns></returns>
  /// <remarks>
  /// Skip logic to identify the current page when the http request is for a file, API method, extension resource file or the search engine site map.
  /// </remarks>
  private static Boolean SkipPageDetection(HttpContext context)
  {
    if (context.Request.Path.HasValue && context.Request.Path != "/")
    {
      // skip page detection when the request is for a known reserved path.
      return KNOWN_NON_PAGE_PATHS.Where(knownPath => context.Request.Path.StartsWithSegments("/" + knownPath, StringComparison.OrdinalIgnoreCase)).Any();
    }

    return false;
  }
}
