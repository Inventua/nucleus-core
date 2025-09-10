using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.FileSystem;

namespace Nucleus.ViewFeatures.Controls;

/// <summary>
/// Represents a folder selection control as a view component for use in Razor views.
/// </summary>
/// <remarks>
/// This control provides a user interface for selecting a folder from the file system. It supports multiple file system providers,
/// navigation through folder hierarchies, and filtering of folder contents. The control is designed to be used in forms where a folder
/// selection is required, such as file upload destinations or folder management features.
/// </remarks>
[ViewComponent(Name = "FolderSelector")]
public class FolderSelector : ViewComponent
{
  /// <summary>
  /// Gets the current Nucleus <see cref="Context"/>.
  /// </summary>
  private Context Context { get; }

  /// <summary>
  /// Gets the file system manager used to interact with folders and providers.
  /// </summary>
  private IFileSystemManager FileSystemManager { get; }

  /// <summary>
  /// Initializes a new instance of the <see cref="FolderSelector"/> class.
  /// </summary>
  /// <param name="Context">The current Nucleus <see cref="Context"/>.</param>
  /// <param name="fileSystemManager">The file system manager instance.</param>
  public FolderSelector(Context Context, IFileSystemManager fileSystemManager)
  {
    this.Context = Context;
    this.FileSystemManager = fileSystemManager;
  }

  /// <summary>
  /// Renders the folder selector control.
  /// </summary>
  /// <param name="site">The site to show folders for. If not specifed, the current site is used.</param>
  /// <param name="model">The <see cref="Folder"/> object representing the currently selected folder.</param>
  /// <param name="propertyName">The name of the view model property to bind the selected folder to. Defaults to "SelectedFolder".</param>
  /// <param name="pattern">A regular expression pattern used to filter folder contents (files and subfolders).</param>
  /// <returns>
  /// An <see cref="IViewComponentResult"/> that renders the folder selector UI.
  /// </returns>
  /// <remarks>
  /// The control retrieves the selected folder and its children, and prepares a view model
  /// for rendering. It supports navigation (including "up one level"), provider switching, and ensures model state consistency.
  /// </remarks>
  public async Task<IViewComponentResult> InvokeAsync(Site site, Folder model, string propertyName, string pattern)
  {
    if (site == null) site = this.Context.Site;

    ViewModels.FolderSelector viewModel = new()
    {
      AreaName = (string)this.ViewContext.RouteData.Values["area"],
      ControllerName = (string)this.ViewContext.RouteData.Values["controller"],
      ExtensionName = (string)this.ViewContext.RouteData.Values["extension"],
      SelectedFolder = model,
      PropertyName = propertyName ?? "SelectedFolder",
      Providers = this.FileSystemManager.ListProviders()
    };

    if (viewModel.SelectedFolder != null)
    {
      if (viewModel.SelectedFolder.Id != Guid.Empty)
      {
        Folder folder = await this.FileSystemManager.GetFolder(site, viewModel.SelectedFolder.Id);

        // handle provider change
        if (folder.Provider != viewModel.SelectedFolder.Provider)
        {
          folder = await this.FileSystemManager.GetFolder(site, viewModel.SelectedFolder.Provider, "");
        }

        viewModel.SelectedFolder = folder;
      }
    }

    if (viewModel.SelectedFolder == null)
    {
      viewModel.SelectedFolder = new();
    }

    // Workaround for model binding issues with nested properties in ASP.NET MVC.
    ModelState.Remove($"{propertyName}.Provider");
    ModelState.Remove($"{propertyName}.Id");
    ModelState.Remove($"{propertyName}.Path");

    // If no provider is selected, default to the first available provider.
    if (String.IsNullOrEmpty(viewModel.SelectedFolder.Provider))
    {
      viewModel.SelectedFolder.Provider = viewModel.Providers.FirstOrDefault()?.Key;
    }

    if (viewModel.SelectedFolder.Id == Guid.Empty)
    {
      viewModel.SelectedFolder = await this.FileSystemManager.GetFolder(site, viewModel.SelectedFolder.Provider, viewModel.SelectedFolder.Path);
    }

    // Populate the folders list with children of the currently selected folder.
    try
    {
      if (viewModel.SelectedFolder.Id != Guid.Empty)
      {
        viewModel.SelectedFolder = await this.FileSystemManager.ListFolder(site, viewModel.SelectedFolder.Id, HttpContext.User, pattern);
        viewModel.SelectedFolder.SortFolders(folder => folder.Name, false);
      }
    }
    catch (System.IO.FileNotFoundException)
    {
    }

    // Add the currently selected folder to the folders list (at the top).
    viewModel.SelectedFolder.Folders.Insert(0, viewModel.SelectedFolder);

    // Add a separator after the currently selected folder, only if there are any child folders.
    if (viewModel.SelectedFolder.Folders.Count > 1)
    {
      viewModel.SelectedFolder.Folders.Insert(1, new Folder()
      {
        Id = Guid.Empty,
        Name = "-"
      });
    }

    // Add an "up one level" folder to the folders list, unless already at the top level.
    if (!String.IsNullOrEmpty(viewModel.SelectedFolder.Path))
    {
      viewModel.SelectedFolder.Folders.Insert(0, new Folder()
      {
        Id = viewModel.SelectedFolder.Parent.Id,
        Name = "..",
        Parent = viewModel.SelectedFolder.Parent.Parent,
        Path = viewModel.SelectedFolder.Parent.Path,
        Permissions = viewModel.SelectedFolder.Parent.Permissions,
        Provider = viewModel.SelectedFolder.Parent.Provider
      });
    }

    return View("~/Shared/Controls/Views/FolderSelector.cshtml", viewModel);
  }
}
