using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.FileSystem;
using Nucleus.Extensions.Authorization;

namespace Nucleus.ViewFeatures.Controls;

/// <summary>
/// Provides a reusable file selector control for selecting files from the site's file system.
/// </summary>
/// <remarks>
/// This ViewComponent renders a file selection UI, allowing users to browse, select, and preview files.
/// It supports multiple file system providers, folder navigation, and permission checks.
/// </remarks>
[ViewComponent(Name = "FileSelector")]
public class FileSelector : ViewComponent
{
  /// <summary>
  /// Gets the current Nucleus <see cref="Nucleus.Abstractions.Models.Context"/>.
  /// </summary>
  private Context Context { get; }

  /// <summary>
  /// Gets the file system manager used to access files and folders.
  /// </summary>
  private IFileSystemManager FileSystemManager { get; }

  /// <summary>
  /// Initializes a new instance of the <see cref="FileSelector"/> class.
  /// </summary>
  /// <param name="Context">The current Nucleus <see cref="Context"/>.</param>
  /// <param name="fileSystemManager">The file system manager instance.</param>
  public FileSelector(Context Context, IFileSystemManager fileSystemManager)
  {
    this.Context = Context;
    this.FileSystemManager = fileSystemManager;
  }

  /// <summary>
  /// Renders the file selector control.
  /// </summary>
  /// <param name="site">The site to display files for. If not specfied, uses the current site.</param>
  /// <param name="file">The currently selected file, or null if no file is selected.</param>
  /// <param name="pattern">A regular expression pattern to filter file names (optional).</param>
  /// <param name="propertyName">The name of the property to bind the selected file to (defaults to "SelectedFile").</param>
  /// <param name="controllerName">The name of the controller which handles the select another action.</param>
  /// <param name="selectActionName">The name of the action to invoke when selecting a provider, folder or file (defaults to null, which causes the current action to be used).</param>
  /// <param name="selectAnotherActionName">The name of the action to invoke when selecting another file (defaults to "SelectAnother").</param>
  /// <param name="target">The data-target which identifies the section which is updated after selection events.</param>
  /// <param name="showSelectAnother">Whether to show the "Select Another" button (defaults to true).</param>
  /// <param name="noFilesMessage">The message to display when no files are available (defaults to "(no files)").</param>
  /// <param name="showImagePreview">Whether to show an image preview for image files (defaults to false).</param>
  /// <returns>
  /// An <see cref="IViewComponentResult"/> that renders the file selector UI.
  /// </returns>
  /// <remarks>
  /// This method prepares the view model, handles file and folder selection logic, applies permission checks,
  /// and returns the view for rendering.
  /// </remarks>
  public async Task<IViewComponentResult> InvokeAsync(Site site, File file, string pattern, string propertyName, string controllerName, string selectActionName, string target, string selectAnotherActionName, Boolean showSelectAnother = true, string noFilesMessage = "(no files)", Boolean showImagePreview = false)
  {
    if (site == null) site = this.Context.Site;

    ViewModels.FileSelector viewModel = new()
    {
      AreaName = (string)this.ViewContext.RouteData.Values["area"],
      ControllerName = String.IsNullOrEmpty(controllerName) ? (string)this.ViewContext.RouteData.Values["controller"] : controllerName,
      ExtensionName = (string)this.ViewContext.RouteData.Values["extension"],
      Target = target,
      SelectedFile = file,
      Providers = this.FileSystemManager.ListProviders(),
      PropertyName = propertyName ?? "SelectedFile",
      ShowSelectAnother = showSelectAnother,
      SelectActionName = selectActionName ?? null,
      SelectAnotherActionName = selectAnotherActionName ?? "SelectAnother",
      NoFilesMessage = noFilesMessage ?? "(no files)",
      ShowImagePreview = showImagePreview,
    };

    if (viewModel.SelectedFile == null)
    {
      viewModel.SelectedFile = new();
    }
    else
    {
      try
      {
        if (viewModel.SelectedFile.Id != Guid.Empty)
        {
          viewModel.SelectedFile = await this.FileSystemManager.GetFile(site, viewModel.SelectedFile.Id);
        }
        else
        {
          // if SelectedFile is not null but doesn't have an ID, that means the user has selected another folder and does not have a file selected yet
          // We re-populate the .SelectedFolder property below.
        }
      }
      catch (System.IO.FileNotFoundException)
      {
        viewModel.SelectedFile = new();
      }
    }

    // https://stackoverflow.com/questions/16816184/mvc-crazy-property-lose-its-value-does-html-hiddenfor-bug
    // https://stackoverflow.com/questions/594600/possible-bug-in-asp-net-mvc-with-form-values-being-replaced/30698787#30698787
    // https://newbedev.com/possible-bug-in-asp-net-mvc-with-form-values-being-replaced
    ModelState.Remove(viewModel.PropertyName + ".Id");
    ModelState.Remove(viewModel.PropertyName + ".Provider");
    ModelState.Remove(viewModel.PropertyName + ".Parent.Id");
    ModelState.Remove(viewModel.PropertyName + ".Path");

    // if no provider is selected, default the selected provider key to the first available
    if (String.IsNullOrEmpty(viewModel.SelectedFile.Provider))
    {
      viewModel.SelectedFile.Provider = viewModel.Providers.FirstOrDefault()?.Key;
    }

    // Populate the folders list with "children" of the currently selected folder
    if (viewModel.SelectedFile?.Parent != null && viewModel.SelectedFile.Parent.Id != Guid.Empty)
    {
      viewModel.SelectedFolder = await this.FileSystemManager.ListFolder(site, viewModel.SelectedFile.Parent.Id, HttpContext.User, pattern);
    }
    else
    {
      // handle default (top) folder 
      Folder selectedFolder = await this.FileSystemManager.GetFolder(site, viewModel.SelectedFile.Provider, viewModel.SelectedFile.Parent?.Path ?? "");

      if (HttpContext.User.HasBrowsePermission(site, selectedFolder))
      {
        viewModel.SelectedFolder = await this.FileSystemManager.ListFolder(site, selectedFolder.Id, HttpContext.User, pattern);
      }
    }

    // copy the selected folder so that changes made below don't get reflected in cache
    viewModel.SelectedFolder = viewModel.SelectedFolder.Copy<Folder>();

    viewModel.SelectedFolder.SortFolders(folder => folder.Name, false);
    viewModel.SelectedFolder.SortFiles(file => file.Name, false);

    // Add the currently selected folder to the folders list (at the top)
    viewModel.SelectedFolder.Folders.Insert(0, viewModel.SelectedFolder);

    // add a separator after the currently selected folder, only if there are any child folders
    if (viewModel.SelectedFolder.Folders.Count > 1)
    {
      viewModel.SelectedFolder.Folders.Insert(1, new Folder()
      {
        Id = Guid.Empty,
        Name = "-"
      });
    }

    // Add a "up one level" folder to the folders list, unless we are already at the top level
    if (!String.IsNullOrEmpty(viewModel.SelectedFolder.Path))
    {
      Folder parentFolder = await this.FileSystemManager.GetFolder(site, viewModel.SelectedFolder.Parent.Id);

      if (HttpContext.User.HasBrowsePermission(site, parentFolder))
      {
        viewModel.SelectedFolder.Folders.Insert(0, new Folder()
        {
          Id = parentFolder.Id,
          Name = "..",
          Parent = parentFolder.Parent,
          Path = parentFolder.Path,
          Permissions = parentFolder.Permissions,
          Provider = parentFolder.Provider
        });
      }
    }
    else
    {
      // if we are at the top level, ensure that the "top" list item has a name
      if (String.IsNullOrEmpty(viewModel.SelectedFolder.Name))
      {
        viewModel.SelectedFolder.Name = "Top-Level Folders";
      }
    }

    if (!String.IsNullOrEmpty(viewModel.SelectedFile.Path))
    {
      // fully populate the SelectedFile property from the file system
      viewModel.SelectedFile = await this.FileSystemManager.GetFile(site, viewModel.SelectedFile.Id);

      // if the user has selected a different provider or folder, set the currenly selected file path to empty
      if (viewModel.SelectedFile.Parent.Provider != viewModel.SelectedFolder.Provider || viewModel.SelectedFile.Parent.Path != viewModel.SelectedFolder.Path)
      {
        viewModel.SelectedFile.Id = Guid.Empty;
        viewModel.SelectedFile.Path = null;
      }
    }

    return View("~/Shared/Controls/Views/FileSelector.cshtml", viewModel);
  }
}
