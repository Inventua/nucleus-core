using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.FileSystem;
using Nucleus.Extensions.Authorization;
using static System.Net.WebRequestMethods;

namespace Nucleus.ViewFeatures.Controls;

/// <summary>
/// Represents a file upload control as a view component for use in Razor views.
/// </summary>
/// <remarks>
/// This control provides a user interface for uploading files to a specified folder in the file system.
/// It supports configuration of the target folder, file type filtering, and UI customization.
/// </remarks>
[ViewComponent(Name = "FileUpload")]
public class FileUpload : ViewComponent
{
  /// <summary>
  /// Gets the current Nucleus <see cref="Context"/>.
  /// </summary>
  private Context Context { get; }

  /// <summary>
  /// Gets the file system manager used to interact with folders and files.
  /// </summary>
  private IFileSystemManager FileSystemManager { get; }

  /// <summary>
  /// Initializes a new instance of the <see cref="FileUpload"/> class.
  /// </summary>
  /// <param name="Context">he current Nucleus <see cref="Context"/>.</param>
  /// <param name="fileSystemManager">The file system manager instance.</param>
  public FileUpload(Context Context, IFileSystemManager fileSystemManager)
  {
    this.Context = Context;
    this.FileSystemManager = fileSystemManager;
  }

  /// <summary>
  /// Renders the file upload control.
  /// </summary>
  /// <param name="site">The site to show folders for/upload files to. If not specified, defaults to the current site.</param>
  /// <param name="folder">The target <see cref="Folder"/> where files will be uploaded.</param>
  /// <param name="filter">A string that defines the file types the file input should accept. This is used as the value of the accept attribute on the rendered upload control. <seealso href="https://developer.mozilla.org/en-US/docs/Web/HTML/Reference/Elements/input/file#accept">Accept attribute</seealso></param>
  /// <param name="controllerName">The name of the controller which handles uploads</param>
  /// <param name="actionName">The name of the controller action to handle the upload. Defaults to "UploadFile".</param>
  /// <param name="controlName">The HTML control name. Defaults to "mediaFile".</param>
  /// <param name="target">The data-target which identifies the section which is updated after selection events.</param>
  /// <param name="text">The button text. Defaults to "Upload File".</param>
  /// <param name="cssClass">The CSS class for the upload button. Defaults to "btn btn-secondary btn-sm ms-auto align-items-center".</param>
  /// <returns>
  /// An <see cref="IViewComponentResult"/> that renders the file upload UI.
  /// </returns>
  /// <remarks>
  /// The control checks user permissions and folder capabilities before enabling file uploads.
  /// </remarks>
  public async Task<IViewComponentResult> InvokeAsync(Site site, Folder folder, string filter, string controllerName, string actionName, string controlName, string target, string text, string cssClass)
  {
    if (site == null) site = this.Context.Site;
      
    ViewModels.FileUpload viewModel = new()
    {
      ControlName = controlName ?? "mediaFile",
      Text = text ?? "Upload File",
      CssClass = cssClass ?? "btn btn-secondary btn-sm ms-auto align-items-center",
      ActionName = actionName ?? "UploadFile",
      ControllerName = String.IsNullOrEmpty(controllerName) ? (string)this.ViewContext.RouteData.Values["controller"] : controllerName,
      AreaName = (string)this.ViewContext.RouteData.Values["area"],
      ExtensionName = (string)this.ViewContext.RouteData.Values["extension"],
      Target = target,
      Filter = filter
    };

    if (folder != null)
    {
      if (folder.Id != Guid.Empty)
      {
        folder = await this.FileSystemManager.GetFolder(site, folder.Id);
      }
    }

    if (folder == null)
    {
      folder = new();
    }

    // if no provider is selected, default the selected provider key to the first available
    if (String.IsNullOrEmpty(folder.Provider))
    {
      folder.Provider = this.FileSystemManager.ListProviders().FirstOrDefault()?.Key;
    }

    if (folder.Id == Guid.Empty)
    {
      folder = await this.FileSystemManager.GetFolder(site, folder.Provider, folder.Path);
    }

    viewModel.Enabled = folder.Capabilities.CanStoreFiles && HttpContext.User.HasEditPermission(site, folder);

    return View("~/Shared/Controls/Views/FileUpload.cshtml", viewModel);
  }
}
