using System;
using System.Collections.Generic;

namespace Nucleus.Abstractions.Models.ClientResources;

/// <summary>
/// Class used to store a list of client resources (scripts, stylesheets and web assemblies) which are used by a page.
/// </summary>
/// <remarks>
/// This class is used by the AddScript, AddStyle and AddWebAssembly Html Helpers in Nucleus.ViewFeatures.
/// </remarks>
public class ClientResources
{
  /// <summary>
  /// Key for page resources object in HttpContext.Items
  /// </summary>
  public const string ITEMS_KEY = "PAGE_RESOURCES";

  /// <summary>
  /// Flag which is set by <see cref="LockScripts"/> to signal that no more scripts should be added.
  /// </summary>
  public Boolean ScriptsLocked { get; private set; }

  /// <summary>
  /// Sets a flag to prevent any more scripts from being added to the <see cref="Scripts"/> list.
  /// </summary>
  /// <remarks>
  /// This method is used in special-case scenarios for applications which need to take full control over the scripts which are 
  /// included in the response.
  /// </remarks>
  public void LockScripts() 
  { 
    this.ScriptsLocked = true;
  }

  /// <summary>
  /// Flag which is set by <see cref="LockStyles"/> to signal that no more scripts should be added.
  /// </summary>
  public Boolean StylesLocked { get; private set; }

  /// <summary>
  /// Sets a flag to prevent any more stylesheets from being added to the <see cref="StyleSheets"/> list.
  /// </summary>
  /// <remarks>
  /// This method is used in special-case scenarios for applications which need to take full control over the stylesheets which are 
  /// included in the response.
  /// </remarks>
  public void LockStyles()
  {
    this.StylesLocked = true;
  }

  /// <summary>
  /// A list of scripts to add to the current page output.
  /// </summary>
  public Dictionary<string, Script> Scripts { get; } = new(StringComparer.OrdinalIgnoreCase);

  /// <summary>
  /// A list of stylesheets to add to the current page output.
  /// </summary>
  public Dictionary<string, StyleSheet> StyleSheets { get; } = new(StringComparer.OrdinalIgnoreCase);

  /// <summary>
  /// A list of Web Assemblies to dynamically load.
  /// </summary>
  public Dictionary<string, WebAssembly> WebAssemblies { get; } = new(StringComparer.OrdinalIgnoreCase);

  /// <summary>
  /// Allowed sources for Content Security Policy for the page, used to control which resources can be loaded 
  /// by the browser.
  /// </summary>
  public Dictionary<string, AllowedSource> AllowedSources { get; } = new(StringComparer.OrdinalIgnoreCase);
}
