using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nucleus.Abstractions.Models.ClientResources;
using Nucleus.Abstractions.Models.Configuration;
using Nucleus.Extensions;

namespace Nucleus.ViewFeatures.HtmlHelpers;

/// <summary>
/// Html helper used to add scripts.
/// </summary>
public static class AddScriptHtmlHelper
{
  /// <summary>
  /// Constant (enum) values used for the (this IHtmlHelper htmlHelper, WellKnownScripts script) overload.
  /// </summary>
  public enum WellKnownScripts
  {
    /// <summary>
    /// Bootstrap
    /// </summary>
    BOOTSTRAP = 10,

    /// <summary>
    /// jQuery
    /// </summary>
    JQUERY = 20,

    /// <summary>
    /// Nucleus common (shared) client-side script.
    /// </summary>
    NUCLEUS_SHARED = 30,

    /// <summary>
    /// Nucleus pagelist script (used by admin pages).
    /// </summary>
    NUCLEUS_PAGELIST = 40,

    /// <summary>
    /// Nucleus admin pages script.
    /// </summary>
    NUCLEUS_ADMIN = 50,

    /// <summary>
    /// Nucleus popup dialog handler script.
    /// </summary>
    NUCLEUS_POPUP = 51,

    /// <summary>
    /// Nucleus toggleswitch control script.
    /// </summary>
    NUCLEUS_TOGGLESWITCH = 60,

    /// <summary>
    /// Nucleus RangeFor control script.
    /// </summary>
    NUCLEUS_RANGEFOR = 61,

    /// <summary>
    /// Nucleus inline editing controls script.
    /// </summary>
    NUCLEUS_EDITMODE = 70,

    /// <summary>
    /// Monaco editor
    /// </summary>
    NUCLEUS_MONACO_EDITOR = 80,

    /// <summary>
    /// Blazor server (blazor.server.js)
    /// </summary>
    [Obsolete("Use BLAZOR_WEB instead. The Blazor server script (blazor-server.js) was deprecated by Microsoft in .NET 8 and its functionality is provided by blazor-web.js.")]
    BLAZOR_SERVER = 90,

    /// <summary>
    /// Blazor server (blazor.web.js)
    /// </summary>
    BLAZOR_WEB = 100,

    /// <summary>
    /// Blazor WebAssembly (blazor.webassembly.js)
    /// </summary>
    BLAZOR_WEBASSEMBLY = 110
  }

  /// <summary>
  /// Constant values used to set script ordering in the AddScript overloads that have an order parameter.  Callers to AddScript can 
  /// also use an integer value, these values are provided for convenience.  Scripts added using 
  /// <see cref="AddScript(HttpContext, string, bool, bool, int, string)"/> can have the same value in the order parameter as another script, in this
  /// case they are ordered by which order AddScript was called in.
  /// </summary>
  public class WellKnownScriptOrders
  {
    /// <summary>
    /// Place the script first/early in the script order. 
    /// </summary>
    public const int EARLY = -1000;

    /// <summary>
    /// Default sort order for well-known scripts.
    /// </summary>
    public const int WELLKNOWN = 0;

    /// <summary>
    /// Default.
    /// </summary>
    public const int DEFAULT = 100;

    /// <summary>
    /// Place the script late in the script order.
    /// </summary>
    public const int LATE = 1000;
  }

  internal const string BOOTSTRAP_VERSION = "5.3.7";
  internal const string JQUERY_VERSION = "3.7.1";
  internal const string MONACO_VERSION = "0.52.2";


  private const string WELLKNOWN_BOOTSTRAP = $"~/Resources/Libraries/Bootstrap/{BOOTSTRAP_VERSION}/js/bootstrap.bundle.js";
  private const string WELLKNOWN_JQUERY = $"~/Resources/Libraries/jQuery/{JQUERY_VERSION}/jquery.js";
  private const string WELLKNOWN_NUCLEUS_SHARED = "~/Resources/js/nucleus-shared.js";
  private const string WELLKNOWN_NUCLEUS_PAGELIST = "~/Resources/js/jquery-pagelist.js";
  private const string WELLKNOWN_NUCLEUS_ADMIN = "~/Resources/js/nucleus-admin.js";
  private const string WELLKNOWN_NUCLEUS_POPUP = "~/Resources/js/nucleus-popup.js";

  private const string WELLKNOWN_NUCLEUS_TOGGLESWITCH = "~/Resources/js/jquery-toggleswitch.js";
  private const string WELLKNOWN_NUCLEUS_RANGEFOR = "~/Resources/js/jquery-rangefor.js";
  private const string WELLKNOWN_NUCLEUS_EDITMODE = "~/Resources/js/nucleus-editmode.js";

  // when we use a new monaco version, paths must also be updated in:
  // - Resources\Libraries\Monaco\Nucleus\monaco-editor.js 
  // - AddStyleHtmlHelper.cs [WELLKNOWN_NUCLEUS_MONACO_EDITOR]
  private const string WELLKNOWN_NUCLEUS_MONACO_EDITOR = "~/Resources/Libraries/Monaco/Nucleus/monaco-editor.js";
  private const string WELLKNOWN_NUCLEUS_MONACO_EDITOR_LOADER = $"~/Resources/Libraries/Monaco/{MONACO_VERSION}/min/vs/loader.js";

  // No longer required: https://github.com/microsoft/monaco-editor/pull/4652
  //private const string WELLKNOWN_NUCLEUS_MONACO_EDITOR_LOADER_NLS = $"~/Resources/Libraries/Monaco/{MONACO_VERSION}/min/vs/editor/editor.main.nls.js";
  private const string WELLKNOWN_NUCLEUS_MONACO_EDITOR_MAIN = $"~/Resources/Libraries/Monaco/{MONACO_VERSION}/min/vs/editor/editor.main.js";

  private const string WELLKNOWN_BLAZOR_SERVER = "~/_framework/blazor.server.js";
  private const string WELLKNOWN_BLAZOR_WEB = "~/_framework/blazor.web.js";
  private const string WELLKNOWN_BLAZOR_WEBASSEMBLY = "~/_framework/blazor.webassembly.js";

  /// <summary>
  /// Add a well-known script.
  /// </summary>
  /// <param name="htmlHelper"></param>
  /// <param name="script"></param>
  /// <returns></returns>
  public static IHtmlContent AddScript(this IHtmlHelper htmlHelper, WellKnownScripts script)
  {
    switch (script)
    {
      case WellKnownScripts.BOOTSTRAP:
        AddWellKnownScript(htmlHelper, WELLKNOWN_BOOTSTRAP);
        break;
      case WellKnownScripts.JQUERY:
        AddWellKnownScript(htmlHelper, WELLKNOWN_JQUERY);
        break;
      case WellKnownScripts.NUCLEUS_SHARED:
        AddWellKnownScript(htmlHelper, WELLKNOWN_NUCLEUS_SHARED);
        break;
      case WellKnownScripts.NUCLEUS_PAGELIST:
        AddWellKnownScript(htmlHelper, WELLKNOWN_NUCLEUS_PAGELIST, true);
        break;
      case WellKnownScripts.NUCLEUS_ADMIN:
        AddWellKnownScript(htmlHelper, WELLKNOWN_NUCLEUS_ADMIN);
        break;
      case WellKnownScripts.NUCLEUS_POPUP:
        AddWellKnownScript(htmlHelper, WELLKNOWN_NUCLEUS_POPUP);
        break;
      case WellKnownScripts.NUCLEUS_TOGGLESWITCH:
        AddWellKnownScript(htmlHelper, WELLKNOWN_NUCLEUS_TOGGLESWITCH);
        break;
      case WellKnownScripts.NUCLEUS_RANGEFOR:
        AddWellKnownScript(htmlHelper, WELLKNOWN_NUCLEUS_RANGEFOR);
        break;
      case WellKnownScripts.NUCLEUS_EDITMODE:
        AddWellKnownScript(htmlHelper, WELLKNOWN_NUCLEUS_EDITMODE);
        break;
      case WellKnownScripts.NUCLEUS_MONACO_EDITOR:
        AddWellKnownScript(htmlHelper, WELLKNOWN_NUCLEUS_MONACO_EDITOR, false);
        AddWellKnownScript(htmlHelper, WELLKNOWN_NUCLEUS_MONACO_EDITOR_LOADER, false);
        // No longer required: https://github.com/microsoft/monaco-editor/pull/4652 
        // AddWellKnownScript(htmlHelper, WELLKNOWN_NUCLEUS_MONACO_EDITOR_LOADER_NLS, true);
        AddWellKnownScript(htmlHelper, WELLKNOWN_NUCLEUS_MONACO_EDITOR_MAIN, false);
        // The Monaco editor uses inline styles extensively, so we have to enable that on Content-Security-Policy
        htmlHelper.AddAllowedSource(AllowedSource.AllowedSourceTypes.StyleSrc, "'unsafe-inline'");
        break;
#pragma warning disable CS0618 // BLAZOR_SERVER is obsolete, but we still support it for backwards compatibility.
      case WellKnownScripts.BLAZOR_SERVER:
        AddWellKnownScript(htmlHelper, WELLKNOWN_BLAZOR_SERVER);
        break;
#pragma warning restore CS0618 
      case WellKnownScripts.BLAZOR_WEB:
        AddWellKnownScript(htmlHelper, WELLKNOWN_BLAZOR_WEB);
        break;
      case WellKnownScripts.BLAZOR_WEBASSEMBLY:
        AddWellKnownScript(htmlHelper, WELLKNOWN_BLAZOR_WEBASSEMBLY);
        break;
    }

    return null;
  }

  /// <summary>
  /// Register the specified script with defaults for well-known scripts, and without the async attribute.
  /// </summary>
  /// <param name="htmlHelper"></param>
  /// <param name="script"></param>
  private static IHtmlContent AddWellKnownScript(IHtmlHelper htmlHelper, string script)
  {
    return AddWellKnownScript(htmlHelper, script, false);
  }

  /// <summary>
  /// Register the specified script with defaults for well-known scripts, and with the async attribute as specified by <paramref name="isAsync"/>.
  /// </summary>
  /// <param name="htmlHelper"></param>
  /// <param name="script"></param>
  /// <param name="isAsync"></param>
  private static IHtmlContent AddWellKnownScript(IHtmlHelper htmlHelper, string script, Boolean isAsync)
  {
    return AddScript(htmlHelper.ViewContext.HttpContext, new Microsoft.AspNetCore.Mvc.Routing.UrlHelper(htmlHelper.ViewContext).Content(htmlHelper.ResolveExtensionUrl(script)), isAsync, false, WellKnownScriptOrders.WELLKNOWN, GetCoreVersion());
  }

  /// <summary>
  /// Register the specified script to be added to the Layout or module's scripts.  Use ~! for the currently executing view path, or ~# for the 
  /// currently executing extension.
  /// </summary>
  /// <param name="htmlHelper"></param>
  /// <param name="scriptPath"></param>
  /// <returns></returns>
  /// <remarks>
  /// Extensions (modules) can use this Html Helper to add scripts to the HEAD block.  The scriptPath can contain the 
  /// tilde (~) character to specify an app-relative path, which should include the extensions folder and your
  /// extension folder name, or the scriptPath can contain the ~! for the currently executing view path, or ~# for the 
  /// currently executing extension. 
  /// </remarks>
  /// <example>
  /// @Html.AddScript("~/Extensions/MyModule/MyModule.js")
  /// </example>
  public static IHtmlContent AddScript(this IHtmlHelper htmlHelper, string scriptPath)
  {
    return AddScript(htmlHelper, scriptPath, false);
  }

  /// <summary>
  /// Register the specified script to be added to the Layout or module's scripts.  Use ~! for the currently executing view path, or ~# for the 
  /// currently executing extension.
  /// </summary>
  /// <param name="htmlHelper"></param>
  /// <param name="scriptPath"></param>
  /// <param name="isAsync"></param>
  /// <returns></returns>
  /// <remarks>
  /// Extensions (modules) can use this Html Helper to add scripts to the HEAD block.  The scriptPath can contain the 
  /// tilde (~) character to specify an app-relative path, which should include the extensions folder and your
  /// extension folder name, or the scriptPath can contain the ~! for the currently executing view path, or ~# for the 
  /// currently executing extension. 
  /// </remarks>
  /// <example>
  /// @Html.AddScript("~/Extensions/MyModule/MyModule.js")
  /// </example>
  public static IHtmlContent AddScript(this IHtmlHelper htmlHelper, string scriptPath, Boolean isAsync)
  {
    return AddScript(htmlHelper.ViewContext.HttpContext, new Microsoft.AspNetCore.Mvc.Routing.UrlHelper(htmlHelper.ViewContext).Content(htmlHelper.ResolveExtensionUrl(scriptPath)), isAsync, false, WellKnownScriptOrders.DEFAULT, GetCallerVersion(htmlHelper));
  }

  /// <summary>
  /// Register the specified script to be added to the Layout or module's scripts.  Use ~! for the currently executing view path, or ~# for the 
  /// currently executing extension.
  /// </summary>
  /// <param name="htmlHelper"></param>
  /// <param name="scriptPath"></param>
  /// <param name="isAsync"></param>
  /// <param name="order"></param>
  /// <returns></returns>
  /// <remarks>
  /// Extensions (modules) can use this Html Helper to add scripts to the HEAD block.  The scriptPath can contain the 
  /// tilde (~) character to specify an app-relative path, which should include the extensions folder and your
  /// extension folder name, or the scriptPath can contain the ~! for the currently executing view path, or ~# for the 
  /// currently executing extension. 
  /// </remarks>
  /// <example>
  /// @Html.AddScript("~/Extensions/MyModule/MyModule.js")
  /// </example>
  public static IHtmlContent AddScript(this IHtmlHelper htmlHelper, string scriptPath, Boolean isAsync, int order)
  {
    return AddScript(htmlHelper.ViewContext.HttpContext, new Microsoft.AspNetCore.Mvc.Routing.UrlHelper(htmlHelper.ViewContext).Content(htmlHelper.ResolveExtensionUrl(scriptPath)), isAsync, false, order, GetCallerVersion(htmlHelper));
  }

  /// <summary>
  /// Register the specified script to be added to the Layout or module's scripts.  Use ~! for the currently executing view path, or ~# for the 
  /// currently executing extension.
  /// </summary>
  /// <param name="htmlHelper"></param>
  /// <param name="scriptPath"></param>
  /// <param name="isAsync"></param>
  /// <param name="isDynamic"></param>
  /// <returns></returns>
  /// <remarks>
  /// Extensions (modules) can use this Html Helper to add scripts to the HEAD block.  The scriptPath can contain the 
  /// tilde (~) character to specify an app-relative path, which should include the extensions folder and your
  /// extension folder name, or the scriptPath can contain the ~! for the currently executing view path, or ~# for the 
  /// currently executing extension. 
  /// </remarks>
  /// <example>
  /// @Html.AddScript("~/Extensions/MyModule/MyModule.js")
  /// </example>
  public static IHtmlContent AddScript(this IHtmlHelper htmlHelper, string scriptPath, Boolean isAsync, Boolean isDynamic)
  {
    return AddScript(htmlHelper.ViewContext.HttpContext, new Microsoft.AspNetCore.Mvc.Routing.UrlHelper(htmlHelper.ViewContext).Content(htmlHelper.ResolveExtensionUrl(scriptPath)), isAsync, isDynamic, WellKnownScriptOrders.DEFAULT, GetCallerVersion(htmlHelper));
  }

  /// <summary>
  /// Register the specified script to be added to the Layout or module's scripts.
  /// </summary>
  /// <param name="context"></param>
  /// <param name="scriptPath"></param>
  /// <param name="isAsync"></param>
  /// <param name="order"></param>
  /// <returns></returns>
  /// <remarks>
  /// This overload is intended for use by extensions which need to add a script from code other than a view.  This overload does not support the 
  /// tilde (~) character to specify an app-relative path.  This overload does not append a version querystring element.
  /// </remarks>
  public static IHtmlContent AddScript(this HttpContext context, string scriptPath, Boolean isAsync, int order)
  {
    return AddScript(context, scriptPath, isAsync, !scriptPath.EndsWith(".js"), order, null);
  }

  /// <summary>
  /// Return the version of one of the Nucleus core assemblies.
  /// </summary>
  /// <remarks>
  /// Well-known scripts are hosted by Nucleus.Web, so their version should come from one of the Nucleus core assemblies.
  /// </remarks>
  /// <returns></returns>
  private static string GetCoreVersion()
  {
    return typeof(AddScriptHtmlHelper).Assembly.GetName().Version.ToString();
  }

  /// <summary>
  /// Return the version of the assembly which contains the calling controller action.
  /// </summary>
  /// <param name="htmlHelper"></param>
  /// <returns></returns>
  private static string GetCallerVersion(IHtmlHelper htmlHelper)
  {
    return ((ControllerActionDescriptor)htmlHelper.ViewContext.ActionDescriptor).ControllerTypeInfo.Assembly.GetName().Version.ToString();
  }

  /// <summary>
  /// Register the specified script to be added to the Layout or module's scripts.
  /// </summary>
  /// <param name="context"></param>
  /// <param name="scriptPath"></param>
  /// <param name="isAsync"></param>
  /// <param name="isDynamic"></param>
  /// <param name="order"></param>
  /// <param name="version"></param>
  internal static IHtmlContent AddScript(HttpContext context, string scriptPath, Boolean isAsync, Boolean isDynamic, int order, string version)
  {
    ResourceFileOptions resourceFileOptions = context.RequestServices.GetService<IOptions<ResourceFileOptions>>().Value;
    ClientResources pageResources = (ClientResources)context.GetClientResources(); 

    if (!pageResources.ScriptsLocked && !pageResources.Scripts.ContainsKey(scriptPath))
    {
      string finalScriptPath = scriptPath;

      if (resourceFileOptions.UseMinifiedJs && scriptPath.StartsWith('/') && !scriptPath.EndsWith(".min.js"))
      {
        Microsoft.AspNetCore.Hosting.IWebHostEnvironment webHostingEnvironment = context.RequestServices.GetService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();
        string minifiedFileName = System.IO.Path.GetFileNameWithoutExtension(finalScriptPath) + ".min" + System.IO.Path.GetExtension(finalScriptPath);

        if (AddStyleHtmlHelper.LocalFileExists(webHostingEnvironment, context.Request.PathBase, scriptPath, minifiedFileName))
        {
          finalScriptPath = string.Concat(scriptPath.AsSpan(0, scriptPath.Length - System.IO.Path.GetFileName(scriptPath).Length), minifiedFileName);
        }
      }

      pageResources.Scripts.Add(scriptPath, new()
      {
        Path = finalScriptPath,
        IsAsync = isAsync,
        IsDynamic = isDynamic,
        Order = order,
        Version = version,
        IsExtensionScript = scriptPath.StartsWith("/" + Nucleus.Abstractions.RoutingConstants.EXTENSIONS_ROUTE_PATH_PREFIX, StringComparison.OrdinalIgnoreCase)
      });
    }

    return new HtmlContentBuilder();
  }

  /// <summary>
  /// Adds the scripts submitted by AddScript to the layout.  This method is intended for use by the Nucleus Core layout.
  /// </summary>
  /// <param name="htmlHelper"></param>
  /// <returns></returns>
  public static IHtmlContent RenderScripts(this IHtmlHelper htmlHelper)
  {
    HtmlContentBuilder scriptOutput = new();

    //Dictionary<string, Nucleus.Abstractions.Models.StaticResources.Script> scripts = (Dictionary<string, Nucleus.Abstractions.Models.StaticResources.Script>)htmlHelper.ViewContext.HttpContext.Items[Nucleus.Extensions.StaticResources.SCRIPTS_ITEMS_KEY] ?? new(StringComparer.OrdinalIgnoreCase);
    ClientResources pageResources = (ClientResources)htmlHelper.ViewContext.HttpContext.GetClientResources();

    if (pageResources.Scripts.Count != 0)
    {
      // Sort to ensure that a specific order is most important, followed by whether the script belongs to an extension.  The sort by IsExtensionScript is
      // so that extension scripts are rendered after core scripts.
      foreach (KeyValuePair<string, Script> script in pageResources.Scripts.OrderBy(script => script.Value.Order).ThenBy(script => script.Value.IsExtensionScript))
      {
        if (!String.IsNullOrEmpty(script.Key))
        {
          TagBuilder builder = new("script");

          builder.Attributes.Add("nonce", htmlHelper.ViewContext.HttpContext.Nonce());

          if (script.Value.IsDynamic)
          {
            builder.Attributes.Add("data-dynamic", "true");
          }
          builder.Attributes.Add("src", script.Value.Path + (!String.IsNullOrEmpty(script.Value.Version) ? (script.Value.Path.Contains('?') ? "&" : "?") + "v=" + script.Value.Version : ""));
          if (script.Value.IsAsync)
          {
            builder.Attributes.Add("async", "");
          }
          scriptOutput.AppendHtml(builder);
        }
      }

      // Once consumed, clear the scripts item to prevent double-rendering in case RenderScripts is called twice.
      pageResources.Scripts.Clear();
    }

    return scriptOutput;
  }
}