using System;
using System.Linq;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Nucleus.Abstractions.Models.ClientResources;
using Nucleus.Extensions;

namespace Nucleus.ViewFeatures.HtmlHelpers;

/// <summary>
/// Html helper used to register Web Assemblies for dynamically loading.
/// </summary>
public static class AddWebAssemblyHtmlHelper
{
  /// <summary>
  /// Register the specified WebAssembly to be dynamically loaded.  Use the ~! prefix for the currently executing view path, or ~# for the 
  /// currently executing extension.
  /// </summary>
  /// <param name="htmlHelper"></param>
  /// <param name="assemblyPath"></param>
  /// <returns></returns>
  /// <remarks>
  /// Extensions (modules) can use this Html Helper to add scripts to the HEAD block.  The scriptPath can contain the 
  /// tilde (~) character to specify an app-relative path, which should include the extensions folder and your
  /// extension folder name, or the scriptPath can contain the ~! for the currently executing view path, or ~# for the 
  /// currently executing extension. 
  /// </remarks>
  /// <example>
  /// @Html.AddWebAssembly("~#/bin/MyModule.wasm")
  /// </example>
  public static IHtmlContent AddWebAssembly(this IHtmlHelper htmlHelper, string assemblyPath)
  {
    // if we are adding webassemblies, then we will want the blazor runtime, so add it automatically
    htmlHelper.AddScript(AddScriptHtmlHelper.WellKnownScripts.BLAZOR_WEB);

    return AddWebAssembly(htmlHelper.ViewContext.HttpContext, new Microsoft.AspNetCore.Mvc.Routing.UrlHelper(htmlHelper.ViewContext).Content(htmlHelper.ResolveExtensionUrl(assemblyPath)), GetCallerVersion(htmlHelper));
  }

  /// <summary>
  /// Register the specified web assembly to be dynamically loaded by the browser.
  /// </summary>
  /// <param name="context"></param>
  /// <param name="assemblyPath"></param>
  /// <param name="version"></param>
  internal static IHtmlContent AddWebAssembly(HttpContext context, string assemblyPath, string version)
  {
    ClientResources pageResources = (ClientResources)context.GetClientResources();

    string finalassemblyPath = assemblyPath;
    string rootPath = context.RequestServices.GetService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>().ContentRootPath;
   
    // .net 9 and later add a "fingerprint" to wasm filenames. We don't want callers to have to specify the 
    // ever-changing fingerprint in their calls to .AddWebAssembly, so we look for the file that they want (with the
    // fingerprint) that matches the file name that they specified.
    if (!System.IO.File.Exists(System.IO.Path.Join(rootPath, assemblyPath)))
    {
      string searchPattern =
        System.IO.Path.GetFileNameWithoutExtension(assemblyPath) + ".*" + System.IO.Path.GetExtension(assemblyPath);

      string[] files = System.IO.Directory.GetFiles(
        System.IO.Path.Join(rootPath , System.IO.Path.GetDirectoryName(assemblyPath)),
        searchPattern,
        System.IO.SearchOption.TopDirectoryOnly);
      if (files.Length > 0)
      {
        // we found a file with the same name, but with a fingerprint in the filename, use it instead
        finalassemblyPath = 
          System.IO.Path.Join( System.IO.Path.GetDirectoryName(assemblyPath), System.IO.Path.GetFileName(files[0]))
          .Replace('\\', '/');
      }
    }

    if (!pageResources.WebAssemblies.ContainsKey(assemblyPath))
    {

      pageResources.WebAssemblies.Add(assemblyPath, new WebAssembly()
      {
        Path = finalassemblyPath,
        Version = version
      });
    }

    return new HtmlContentBuilder();
  }

  /// <summary>
  /// Adds the scripts submitted by AddWebAssembly to the layout.  This method is intended for use by the Nucleus Core layout.
  /// </summary>
  /// <param name="htmlHelper"></param>
  /// <returns></returns>
  public static IHtmlContent RenderWebAssemblies(this IHtmlHelper htmlHelper)
  {
    HtmlContentBuilder output = new();

    ClientResources pageResources = (ClientResources)htmlHelper.ViewContext.HttpContext.GetClientResources();

    if (pageResources.WebAssemblies.Count != 0)
    {
      // add 'wasm-unsafe-eval' to content security policy so that the browser can execute web assemblies. 
      htmlHelper.AddAllowedSource(AllowedSource.AllowedSourceTypes.ScriptSrc, "'wasm-unsafe-eval'");
      
      TagBuilder builder = new("script");
      builder.Attributes.Add("nonce", htmlHelper.ViewContext.HttpContext.Nonce());
      string assembliesArrayItems = String.Join(',', pageResources.WebAssemblies.Values.Select(webAssembly => $"'{webAssembly.Path}?ver={webAssembly.Version}'"));
      builder.InnerHtml.AppendHtml($"Page.AddWasmRuntimeAssemblies( [{assembliesArrayItems}] );");
      output.AppendHtml(builder);

      // Once consumed, clear the webassemblies list to prevent double-rendering in case RenderWebAssemblies is called twice.
      pageResources.WebAssemblies.Clear();      
    }

    return output;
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
}