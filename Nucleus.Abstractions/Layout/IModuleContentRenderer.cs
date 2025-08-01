using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nucleus.Abstractions.Models;

namespace Nucleus.Abstractions.Layout;

/// <summary>
/// Defines the interface for the module content renderer.
/// </summary>
/// <remarks>
/// A module content renderer renders the modules that make up a "pane" in a page.
/// </remarks>
/// <internal></internal>
public interface IModuleContentRenderer
{
  /// <summary>
  /// Render the module instances within the specified pane.
  /// </summary>
  /// <param name="viewContext"></param>
  /// <param name="paneName"></param>
  /// <returns></returns>
  public Task<IHtmlContent> RenderPaneAsync(ViewContext viewContext, string paneName);

  /// <summary>
  /// Render a module's "View" action.
  /// </summary>
  /// <param name="viewContext"></param>
  /// <param name="module"></param>
  /// <param name="renderContainer">Specifies whether to wrap the module output in a container.</param>
  /// <returns></returns>

  public Task<IHtmlContent> RenderModuleView(ViewContext viewContext, PageModule module, Boolean renderContainer);

  /// <summary>
  /// Render a module's "Edit" action.
  /// </summary>
  /// <param name="viewContext"></param>
  /// <param name="module"></param>
  /// <param name="renderContainer">Specifies whether to wrap the module output in a container.</param>
  /// <returns></returns>
  public Task<IHtmlContent> RenderModuleEditor(ViewContext viewContext, PageModule module, Boolean renderContainer);


  /// <summary>
  /// Render the specified control panel extension.
  /// </summary>
  /// <param name="viewContext"></param>
  /// <param name="controlPanelExtension">Specifies the control panel extension being rendered.</param>
  /// <returns></returns>
  public Task<IHtmlContent> RenderControlPanelExtension(ViewContext viewContext, ControlPanelExtensionDefinition controlPanelExtension);
}
