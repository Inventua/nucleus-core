using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Configuration;
using Nucleus.Abstractions.Models.FileSystem;
using Nucleus.Abstractions.Models.Paging;
using Nucleus.Abstractions.Models.Permissions;
using Nucleus.Abstractions.Search;
using Nucleus.Extensions;
using Nucleus.Extensions.Authorization;
using Nucleus.Extensions.Logging;
using Nucleus.Web.Admin.Controllers.Shared;
using System.IO.Compression;
using System.Linq.Expressions;
using static Nucleus.Web.Admin.ViewModels.FileSystem;

namespace Nucleus.Web.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SITE_ADMIN_POLICY)]
public class FileSystemController : Controller
{
  private const string CURRENT_FOLDER_COOKIE_NAME = "nucleus-current-folder";

  private ILogger<FileSystemController> Logger { get; }
  private Context Context { get; }
  private IFileSystemManager FileSystemManager { get; }
  private IRoleManager RoleManager { get; }
  private IUserManager UserManager { get; }
  private FileSystemProviderFactoryOptions FileSystemOptions { get; }
  private IEnumerable<ISearchProvider> SearchProviders { get; }


  public FileSystemController(ILogger<FileSystemController> Logger, Context Context, IEnumerable<ISearchProvider> searchProviders, IOptions<FileSystemProviderFactoryOptions> fileSystemOptions, IUserManager userManager, IRoleManager roleManager, IFileSystemManager fileSystemManager)
  {
    this.Logger = Logger;
    this.Context = Context;
    this.FileSystemOptions = fileSystemOptions.Value;
    this.UserManager = userManager;
    this.RoleManager = roleManager;
    this.FileSystemManager = fileSystemManager;
    this.SearchProviders = searchProviders;
  }

  /// <summary>
  /// Handle the initial GET request for the files page.
  /// </summary>		
  /// <remarks>
  /// This action checks for a "current folder cookie".
  /// </remarks>
  [HttpGet]
  [HttpPost]
  public async Task<ActionResult> Index(Guid folderId, ViewModels.FileSystem.SortOrders? sortKey, Boolean? sortDescending)
  {
    if (folderId == Guid.Empty)
    {
      // Use the current folder cookie.  This cookie is created/updated in BuildViewModel().
      _ = Guid.TryParse(ControllerContext.HttpContext.Request.Cookies["nucleus-current-folder"], out folderId);
    }

    return await Navigate
    (
      new()
      {
        SelectedSortKey = sortKey ?? SortOrders.Type,
        SelectedSortDescending = sortDescending ?? false
      },
      folderId, Guid.Empty
    );
  }

  /// <summary>
  /// Display the selected file's folder, with the file highlighted.
  /// </summary>		
  /// <remarks>
  /// This action checks for a "current folder cookie".
  /// </remarks>
  [HttpGet]
  public async Task<ActionResult> SelectFile(Guid fileId)
  {
    Nucleus.Abstractions.Models.FileSystem.File file = await this.FileSystemManager.GetFile(this.Context.Site, fileId);
    return await Navigate(new(), file.Parent.Id, fileId);
  }

  /// <summary>
  /// Display the selected file
  /// </summary>		
  /// <remarks>
  /// This action checks for a "current folder cookie".
  /// </remarks>
  [HttpGet]
  public async Task<ActionResult> ViewFile(Guid id)
  {
    Nucleus.Abstractions.Models.FileSystem.File file = await this.FileSystemManager.GetFile(this.Context.Site, id);

    if (file == null)
    {
      return BadRequest();
    }

    if (!User.HasViewPermission(this.Context.Site, file.Parent))
    {
      return Forbid();
    }

    if (file.Height == null || file.Width == null)
    {
      // get image dimensions if they are not already stored. If the ContentType of the file does not indicate that it is an image,
      // GetImageDimensions() doesn't do anything, so we don't need to check the file type here.
      await file.GetImageDimensions(this.Context.Site, this.FileSystemManager);
    }

    ViewModels.FileSystemViewer viewModel = new() { File = file };
    return View("_Viewer", viewModel);
  }

  /// <summary>
  /// Handle subsequent folder navigation.
  /// </summary>
  /// <remarks>
  /// This action DOES NOT check for a "current folder cookie".
  /// </remarks>		
  [HttpPost]
  public async Task<ActionResult> Navigate(ViewModels.FileSystem viewModel, Guid folderId, Guid fileId)
  {
    Folder folder;

    if (folderId == Guid.Empty)
    {
      folderId = viewModel.Folder.Id;
    }

    if (folderId == Guid.Empty)
    {
      folder = null;
    }
    else
    {
      try
      {
        folder = await this.FileSystemManager.GetFolder(this.Context.Site, folderId);

        // handle provider change/selection in the UI
        if (viewModel.SelectedProviderKey != null && folder?.Provider != viewModel.SelectedProviderKey)
        {
          folder = null;
        }
      }
      catch (System.IO.FileNotFoundException)
      {
        // this handles the case where the "most recent" folder has been deleted
        folder = null;
      }
    }

    viewModel = await BuildViewModel(viewModel, folder, fileId);

    return View("Index", viewModel);
  }

  [HttpPost]
  public async Task<ActionResult> Search(ViewModels.FileSystemSearchResults viewModel)
  {
    if (String.IsNullOrEmpty(viewModel.SearchTerm))
    {
      return BadRequest("Search term is required.");
    }

    ISearchProvider searchProvider = this.SearchProviders.FirstOrDefault();
    if (this.Context.Site.SiteSettings.TryGetValue(Site.SiteSearchSettingsKeys.DEFAULT_SEARCH_PROVIDER, out string defaultSearchProvider))
    {
      searchProvider = this.SearchProviders
        .Where(provider => provider.GetType().FullName == defaultSearchProvider).FirstOrDefault() ?? this.SearchProviders.FirstOrDefault();
    }

    if (searchProvider == null)
    {
      throw new InvalidOperationException("There is no search provider selected.");
    }

    // we have to keep re-populating the page sizes, because they aren't the default, and available page sizes aren't sent back in the response
    viewModel.PagingSettings.PageSizes = [250, 500];

    viewModel.Results = await searchProvider.Search(await BuildSearchQuery(viewModel.SearchTerm, viewModel.PagingSettings));

    // add the path to file titles
    foreach (SearchResult searchResult in viewModel.Results.Results)
    {
      if (searchResult.Scope == Nucleus.Abstractions.Models.FileSystem.File.URN)
      {
        try
        {
          Nucleus.Abstractions.Models.FileSystem.File file = await this.FileSystemManager.GetFile(this.Context.Site, searchResult.SourceId.Value);
          //searchResult.Title = $"{searchResult.Title} [{file.Parent.Provider}/{file.Parent.Path}]";
          viewModel.ResultPaths[searchResult.SourceId.Value] = $"{file.Parent.Provider}/{file.Parent.Path}";
        }
        catch (System.IO.FileNotFoundException)
        {
          // suppress exception
        }
      }
      else if (searchResult.Scope == Nucleus.Abstractions.Models.FileSystem.Folder.URN)
      {
        try
        {
          Nucleus.Abstractions.Models.FileSystem.Folder folder = await this.FileSystemManager.GetFolder(this.Context.Site, searchResult.SourceId.Value);
          viewModel.ResultPaths[searchResult.SourceId.Value] = $"{folder.Parent.Provider}/{folder.Parent.Path}";
        }
        catch (System.IO.FileNotFoundException)
        {
          // suppress exception
        }
      }
    }

    viewModel.PagingSettings.TotalCount = Convert.ToInt32(viewModel.Results.Total);

    return View("_SearchResults", viewModel);
  }

  /// <summary>
  /// Display the Create Folder dialog
  /// </summary>
  /// <param name="viewModel"></param>
  /// <param name="path"></param>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> ShowCreateFolderDialog(Guid folderId)
  {
    return View("CreateFolder", await BuildCreateFolderViewModel(new Folder() { Id = folderId }));
  }

  /// <summary>
  /// Show the folder permissions UI
  /// </summary>
  /// <param name="viewModel"></param>
  /// <param name="path"></param>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> EditFolderSettings(ViewModels.FileSystem viewModel)
  {
    return View("FolderSettings", await BuildViewModel(viewModel, true));
  }

  /// <summary>
  /// Show the folder or file meta-data UI
  /// </summary>
  /// <param name="viewModel"></param>
  /// <param name="path"></param>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> EditMetaData(ViewModels.FileSystem viewModel, Guid folderId, Guid fileId)
  {
    viewModel = await BuildViewModel(viewModel, true);

    if (folderId != Guid.Empty)
    {
      viewModel.SelectedItem = await this.FileSystemManager.GetFolder(this.Context.Site, folderId);
    }
    else if (fileId != Guid.Empty)
    {
      viewModel.SelectedItem = await this.FileSystemManager.GetFile(this.Context.Site, fileId);
    }

    return View("MetaData", viewModel);
  }

  [HttpPost]
  public async Task<ActionResult> AddFolderPermissionRole(ViewModels.FileSystem viewModel)
  {
    viewModel.Folder.Path = viewModel.Folder.Path ?? "";
    if (viewModel.SelectedFolderRoleId != Guid.Empty)
    {
      viewModel.Folder.Permissions = await ConvertPermissions(viewModel.FolderPermissions);
      await this.FileSystemManager.CreatePermissions(this.Context.Site, viewModel.Folder, await this.RoleManager.Get(viewModel.SelectedFolderRoleId));
    }

    // once a role has been added in the UI, the copy permissions function won't work properly until the folder is saved, so disable it
    viewModel.DisableCopyFolderPermissions = true;

    return View("FolderSettings", await BuildViewModel(viewModel, false));
  }

  [HttpPost]
  public async Task<ActionResult> DeleteFolderPermissionRole(ViewModels.FileSystem viewModel, Guid id)
  {
    viewModel.Folder.Permissions = await ConvertPermissions(viewModel.FolderPermissions);

    foreach (Permission permission in viewModel.Folder.Permissions.ToList())
    {
      if (permission.Role.Id == id)
      {
        viewModel.Folder.Permissions.Remove(permission);
      }
    }

    viewModel.FolderPermissions = viewModel.Folder.Permissions.ToPermissionsList(this.Context.Site);

    // once a role has been added in the UI, the copy permissions function won't work properly until the folder is saved, so disable it
    viewModel.DisableCopyFolderPermissions = true;

    return View("FolderSettings", await BuildViewModel(viewModel, false));
  }

  [HttpPost]
  public async Task<ActionResult> SaveFolderSettings(ViewModels.FileSystem viewModel)
  {
    Folder folder = await this.FileSystemManager.GetFolder(this.Context.Site, viewModel.Folder.Id);
    viewModel.Folder.CopyDatabaseValuesTo(folder);
    folder.Permissions = await ConvertPermissions(viewModel.FolderPermissions);

    await this.FileSystemManager.SaveFolder(this.Context.Site, folder);
    await this.FileSystemManager.SaveFolderPermissions(this.Context.Site, folder);

    return await Navigate(new(), viewModel.Folder.Id, Guid.Empty);
  }

  [HttpPost]
  public async Task<ActionResult> SaveFolderMetaData(ViewModels.FileSystem viewModel)
  {
    Folder folder = await this.FileSystemManager.GetFolder(this.Context.Site, viewModel.SelectedItem.Id);

    folder.Description = viewModel.SelectedItem.Description;

    await this.FileSystemManager.SaveFolder(this.Context.Site, folder);

    return await Navigate(new(), viewModel.Folder.Id, Guid.Empty);
  }

  [HttpPost]
  public async Task<ActionResult> SaveFileMetaData(ViewModels.FileSystem viewModel)
  {
    Abstractions.Models.FileSystem.File file = await this.FileSystemManager.GetFile(this.Context.Site, viewModel.SelectedItem.Id);

    file.Description = viewModel.SelectedItem.Description;

    await this.FileSystemManager.SaveFile(this.Context.Site, file);

    return await Navigate(new(), viewModel.Folder.Id, Guid.Empty);
  }

  /// <summary>
  /// Create the specified folder
  /// </summary>
  /// <param name="viewModel"></param>
  /// <param name="path"></param>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> CreateFolder(ViewModels.FileSystemCreateFolder viewModel)
  {
    Folder parentFolder = await this.FileSystemManager.GetFolder(this.Context.Site, viewModel.Folder.Id);
    Folder newFolder = await this.FileSystemManager.CreateFolder(this.Context.Site, parentFolder.Provider, parentFolder.Path, viewModel.NewFolder);

    return View("Index", await BuildViewModel(new ViewModels.FileSystem(), newFolder, Guid.Empty));
  }

  [HttpPost]
  public async Task<ActionResult> ShowDeleteDialog(ViewModels.FileSystem viewModel)
  {
    IEnumerable<FileSystemItem> selectedFolders = viewModel.Items
      .Where(viewItem => viewItem.Item.IsSelected && viewItem.TypeName == typeof(Folder).AssemblyQualifiedName)
      .Select(viewItem => viewItem.Item);

    IEnumerable<FileSystemItem> selectedFiles = viewModel.Items
      .Where(viewItem => viewItem.Item.IsSelected && viewItem.TypeName == typeof(Nucleus.Abstractions.Models.FileSystem.File).AssemblyQualifiedName)
      .Select(viewItem => viewItem.Item);

    if (!selectedFolders.Any() && !selectedFiles.Any())
    {
      return BadRequest(new ProblemDetails()
      {
        Title = "Delete",
        Detail = "Please select one or more files or folders."
      });
    }

    List<string> nonEmptyFolders = [];
    foreach (Folder selectedFolder in selectedFolders)
    {
      Folder folderDetails = await this.FileSystemManager.ListFolder(this.Context.Site, selectedFolder.Id, HttpContext.User, "");
      if (folderDetails != null && (folderDetails.Files.Count != 0 || folderDetails.Folders.Count != 0))
      {
        nonEmptyFolders.Add($"'{folderDetails.Name}'");
      }
    }

    if (nonEmptyFolders.Count != 0)
    {
      if (nonEmptyFolders.Count > 1)
      {
        string last = nonEmptyFolders.Last();
        nonEmptyFolders.Remove(last);
        nonEmptyFolders.Add($"and {last}");
      }

      return BadRequest(new ProblemDetails()
      {
        Title = "Delete",
        Detail = $"The folder{(nonEmptyFolders.Count > 1 ? "s" : "")} {String.Join(", ", nonEmptyFolders)} contain{(nonEmptyFolders.Count == 1 ? "s" : "")} one or more files or folders.  You must delete the folders/files within {(nonEmptyFolders.Count > 1 ? "each" : "this")} folder before you can delete it."
      });
    }

    return View("Delete", await BuildDeleteViewModel(viewModel));
  }

  [HttpPost]
  public async Task<ActionResult> Download(ViewModels.FileSystem viewModel)
  {
    IEnumerable<FileSystemItem> selectedFolders = viewModel.Items
      .Where(viewItem => viewItem.Item.IsSelected && viewItem.TypeName == typeof(Folder).AssemblyQualifiedName)
      .Select(viewItem => viewItem.Item);

    IEnumerable<FileSystemItem> selectedFiles = viewModel.Items
      .Where(viewItem => viewItem.Item.IsSelected && viewItem.TypeName == typeof(Nucleus.Abstractions.Models.FileSystem.File).AssemblyQualifiedName)
      .Select(viewItem => viewItem.Item);

    if (!selectedFolders.Any() && !selectedFiles.Any())
    {
      return NoContent();
    }

    if (!selectedFolders.Any() && selectedFiles.Count() == 1)
    {
      // one file selected, download as-is
      Nucleus.Abstractions.Models.FileSystem.File downloadFile = await this.FileSystemManager.GetFile(this.Context.Site, selectedFiles.First().Id);

      Response.GetTypedHeaders().ContentDisposition = new("attachment")
      {
        FileName = downloadFile.Name
      };

      return File(await this.FileSystemManager.GetFileContents(this.Context.Site, downloadFile), downloadFile.GetMIMEType(true));
    }

    System.IO.MemoryStream output = new();
    ZipArchive archive = new(output, ZipArchiveMode.Create, true, System.Text.Encoding.UTF8);

    foreach (var item in selectedFolders)
    {
      await AddFolderToZip(archive, item.Id);
    }

    foreach (FileSystemItem selectedItem in selectedFiles)
    {
      Nucleus.Abstractions.Models.FileSystem.File file = await this.FileSystemManager.GetFile(this.Context.Site, selectedItem.Id);
      ZipArchiveEntry entry = archive.CreateEntry(file.Name);
      using (System.IO.Stream outputStream = entry.Open())
      {
        using (System.IO.Stream inputStream = await this.FileSystemManager.GetFileContents(this.Context.Site, file))
        {
          await (inputStream).CopyToAsync(outputStream);
        }
      }
    }

    archive.Dispose();
    output.Position = 0;

    Response.GetTypedHeaders().ContentDisposition = new("attachment");
    return File(output, "application/zip");
  }

  private async Task AddFolderToZip(ZipArchive archive, Guid folderId)
  {
    Folder folder = await this.FileSystemManager.ListFolder(this.Context.Site, folderId, HttpContext.User, "");

    foreach (Nucleus.Abstractions.Models.FileSystem.File file in folder.Files)
    {
      // Zip file paths always use "\" as a delimiter
      ZipArchiveEntry entry = archive.CreateEntry(file.Path.Replace('/', '\\'));
      using (System.IO.Stream stream = entry.Open())
      {
        await (await this.FileSystemManager.GetFileContents(this.Context.Site, file)).CopyToAsync(stream);
      }
    }

    foreach (Folder subFolder in folder.Folders)
    {
      await AddFolderToZip(archive, subFolder.Id);
    }
  }

  [HttpPost]
  public async Task<ActionResult> DeleteSelected(ViewModels.FileSystemDelete viewModel)
  {
    viewModel.Folder = await this.FileSystemManager.GetFolder(this.Context.Site, viewModel.Folder.Id);

    if (viewModel.SelectedFolders != null)
    {
      foreach (var item in viewModel.SelectedFolders)
      {
        await this.FileSystemManager.DeleteFolder(this.Context.Site, await this.FileSystemManager.GetFolder(this.Context.Site, item.Id), false);
      }
    }

    if (viewModel.SelectedFiles != null)
    {
      foreach (var item in viewModel.SelectedFiles)
      {
        await this.FileSystemManager.DeleteFile(this.Context.Site, await this.FileSystemManager.GetFile(this.Context.Site, item.Id));
      }
    }

    return View("Index", await BuildViewModel(new ViewModels.FileSystem() { SelectedProviderKey = viewModel.Folder.Provider }, viewModel.Folder, Guid.Empty));
  }

  [HttpPost]
  public async Task<ActionResult> ShowRenameDialog(ViewModels.FileSystem input)
  {
    ViewModels.FileSystemRename viewModel = new();
    FileSystemItemView existing;
    FileSystemItem existingItem = null;

    existing = input.Items.Where(folder => folder.Item.IsSelected).FirstOrDefault();
    if (existing != null)
    {
      if (existing.TypeName == typeof(Folder).AssemblyQualifiedName)
      {
        existingItem = await this.FileSystemManager.GetFolder(this.Context.Site, existing.Item.Id);
      }
      else if (existing.TypeName == typeof(Nucleus.Abstractions.Models.FileSystem.File).AssemblyQualifiedName)
      {
        existingItem = await this.FileSystemManager.GetFile(this.Context.Site, existing.Item.Id);
      }
    }
    else
    {
      return BadRequest(new ProblemDetails()
      {
        Title = "Rename",
        Detail = "Please select an item to rename."
      });
    }

    if (existingItem != null)
    {
      viewModel.SelectedItemId = existingItem.Id;
      viewModel.SelectedItemName = existingItem.Name;

      if (!existingItem.Capabilities.CanRename)
      {
        Abstractions.FileSystemProviders.FileSystemProviderInfo provider = this.FileSystemManager.ListProviders().Where(provider => provider.Key == input.SelectedItem.Provider).FirstOrDefault();
        return BadRequest(new ProblemDetails()
        {
          Title = "Rename",
          Detail = $"The selected item cannot be renamed because the file system provider for '{provider?.Name}' does not support renaming {(input.SelectedItem is Folder ? "folders" : "files")}."
        });
      }
    }

    return View("Rename", viewModel);
  }

  [HttpPost]
  public async Task<ActionResult> Rename(ViewModels.FileSystemRename viewModel)
  {
    FileSystemItem existing;

    try
    {
      existing = await this.FileSystemManager.GetFolder(this.Context.Site, viewModel.SelectedItemId);
    }
    catch (System.IO.FileNotFoundException)
    {
      try
      {
        existing = await this.FileSystemManager.GetFile(this.Context.Site, viewModel.SelectedItemId);
      }
      catch (System.IO.FileNotFoundException)
      {
        existing = null;
      }
    }

    if (existing == null)
    {
      return NotFound();
    }

    if (existing is Nucleus.Abstractions.Models.FileSystem.File)
    {
      await this.FileSystemManager.RenameFile(this.Context.Site, existing as Nucleus.Abstractions.Models.FileSystem.File, viewModel.SelectedItemName);
    }
    else if (existing is Folder)
    {
      await this.FileSystemManager.RenameFolder(this.Context.Site, existing as Folder, viewModel.SelectedItemName);
    }

    return View("Index", await BuildViewModel(new ViewModels.FileSystem() { SelectedProviderKey = existing.Provider }, viewModel.Folder, viewModel.SelectedItemId));
  }

  [HttpPost]
  public async Task<ActionResult> UploadFile(ViewModels.FileSystem viewModel, [FromForm] List<IFormFile> mediaFiles)
  {
    Nucleus.Abstractions.Models.FileSystem.File uploadedFile = null;

    viewModel.Folder = await this.FileSystemManager.GetFolder(this.Context.Site, viewModel.Folder.Id);

    foreach (IFormFile file in mediaFiles)
    {
      if (file != null)
      {
        using (System.IO.Stream fileStream = file.OpenReadStream())
        {
          uploadedFile = await this.FileSystemManager.SaveFile(this.Context.Site, viewModel.SelectedProviderKey, viewModel.Folder.Path, file.FileName, fileStream, true);
        }
      }
      else
      {
        return BadRequest();
      }
    }

    viewModel = await BuildViewModel(viewModel, viewModel.Folder, uploadedFile?.Id ?? Guid.Empty);

    return View("Index", viewModel);
  }

  [HttpPost]
  public async Task<ActionResult> UploadArchive(ViewModels.FileSystem viewModel, [FromForm] IFormFile archiveFile)
  {
    List<string> errors = [];
    viewModel.Folder = await this.FileSystemManager.GetFolder(this.Context.Site, viewModel.Folder.Id);
    if (archiveFile != null)
    {
      using (System.IO.Stream fileStream = archiveFile.OpenReadStream())
      {
        ZipArchive archive = new(fileStream);

        foreach (ZipArchiveEntry entry in archive.Entries)
        {
          Boolean isValid = false;
          AllowedFileType fileType = this.FileSystemOptions.AllowedFileTypes.Where(allowedtype => allowedtype.FileExtensions.Contains(System.IO.Path.GetExtension(entry.Name), StringComparer.OrdinalIgnoreCase)).FirstOrDefault();
          if (fileType != null)
          {
            if (fileType.Restricted && !this.User.IsSiteAdmin(this.Context.Site))
            {
              errors.Add($"'{entry.FullName}' permission denied for file type '{System.IO.Path.GetExtension(entry.Name)}'.");
              Logger.LogWarning("Zip File upload [filename: '{filename}'] blocked: File type Permission Denied.", entry.FullName);
            }

            using (System.IO.Stream stream = entry.Open())
            {
              isValid = fileType.IsValid(stream);
              if (!isValid)
              {
                errors.Add($"'{entry.FullName}': file content does not match any of the file signatures for file type '{System.IO.Path.GetExtension(entry.Name)}'.");
                Logger.LogError("ALERT: File content of file '{filename}' uploaded by '{user}' / {userid} : signature [{sample}] does not match any of the file signatures for file type '{filetype}'. The file was not extracted from the uploaded zip [{zipfile}].", entry.FullName, this.User.Identity.Name, this.User.GetUserId(), Convert.ToHexString(Nucleus.Extensions.AllowedFileTypeExtensions.GetSample(stream)), System.IO.Path.GetExtension(entry.Name), archiveFile.FileName);
              }
              else
              {
                string folderName = System.IO.Path.GetDirectoryName(entry.FullName);
                await EnsureFolderExists(viewModel.SelectedProviderKey, viewModel.Folder.Path, folderName);
                await this.FileSystemManager.SaveFile(this.Context.Site, viewModel.SelectedProviderKey, System.IO.Path.Join(viewModel.Folder.Path, folderName), entry.Name, fileStream, true);
              }
            }
          }
        }
      }
      if (errors.Count > 0)
      {
        viewModel.ErrorMessage = $"{errors.Count} file{(errors.Count > 1 ? "s" : "")} were blocked: <ul>" + string.Join("", errors.Select(err => $"<li>{err}</li>")) + "</ul>";
      }
    }
    else
    {
      return BadRequest();
    }

    viewModel = await BuildViewModel(viewModel, viewModel.Folder, Guid.Empty);

    return View("Index", viewModel);
  }


  [HttpPost]
  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SITE_ADMIN_POLICY)]
  public async Task<ActionResult> CopyPermissionsReplaceAll(ViewModels.FileSystem viewModel)
  {
    if (await this.FileSystemManager.CopyPermissionsToDescendants(this.Context.Site, viewModel.Folder, User, CopyPermissionOperation.Replace))
    {
      return Json(new { Title = "Copy Permissions to Descendants", Message = "Permissions were copied successfully.", Icon = "alert" });
    }
    else
    {
      return BadRequest();
    }
  }

  [HttpPost]
  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SITE_ADMIN_POLICY)]
  public async Task<ActionResult> CopyPermissionsMerge(ViewModels.FileSystem viewModel)
  {
    if (await this.FileSystemManager.CopyPermissionsToDescendants(this.Context.Site, viewModel.Folder, User, CopyPermissionOperation.Merge))
    {
      return Json(new { Title = "Copy Permissions to Descendants", Message = "Permissions were copied successfully.", Icon = "alert" });
    }
    else
    {
      return BadRequest();
    }
  }


  /// <summary>
  /// Make sure that the item folder exists by iterating through the item folders and checking/creating them.
  /// </summary>
  /// <param name="targetFolder"></param>
  /// <param name="itemFolder"></param>
  /// <remarks>
  /// Zip file paths always use "\" as a delimiter, so we shouldn't use System.IO.Path.AltDirectorySeparatorChar / System.IO.Path.DirectorySeparatorChar
  /// which can be different depending on platform.
  /// </remarks>
  private async Task EnsureFolderExists(string provider, string targetFolder, string itemFolder)
  {
    string subFolderName = targetFolder;
    foreach (string ancestorFolder in itemFolder.Split(['\\']))
    {
      try
      {
        subFolderName = System.IO.Path.Join(subFolderName, ancestorFolder);
        Folder folder = await this.FileSystemManager.GetFolder(this.Context.Site, provider, subFolderName);
      }
      catch (System.IO.FileNotFoundException)
      {
        await this.FileSystemManager.CreateFolder(this.Context.Site, provider, System.IO.Path.GetDirectoryName(subFolderName), System.IO.Path.GetFileName(subFolderName));
      }
    }
  }
  private async Task<List<Permission>> ConvertPermissions(PermissionsList permissions)
  {
    if (permissions == null) return null;

    await RebuildPermissions(permissions);

    return permissions.ToList();
  }

  private async Task RebuildPermissions(PermissionsList permissions)
  {
    if (permissions == null) return;

    foreach (KeyValuePair<Guid, PermissionsListItem> rolePermissions in permissions)
    {
      foreach (Permission permission in rolePermissions.Value.Permissions)
      {
        permission.Role = await this.RoleManager.Get(rolePermissions.Key);

        rolePermissions.Value.Role = permission.Role;
      }
    }
  }

  private async Task<ViewModels.FileSystem> BuildViewModel(ViewModels.FileSystem input, Folder folder, Guid fileId)
  {
    ViewModels.FileSystem viewModel = new()
    {
      SelectedProviderKey = input?.SelectedProviderKey ?? folder?.Provider,
      Providers = this.FileSystemManager.ListProviders(),
      SelectedFileId = fileId,
      ErrorMessage = input?.ErrorMessage,
      SelectedSortKey = input?.SelectedSortKey ?? SortOrders.Type,
      SelectedSortDescending = input?.SelectedSortDescending ?? false
    };

    if (String.IsNullOrEmpty(viewModel.SelectedProviderKey))
    {
      viewModel.SelectedProviderKey = viewModel.Providers.FirstOrDefault()?.Key;
    }

    if (!String.IsNullOrEmpty(viewModel.SelectedProviderKey))
    {
      if (folder == null)
      {
        folder = await this.FileSystemManager.GetFolder(this.Context.Site, viewModel.SelectedProviderKey, "");
      }
      else
      {
        folder = await this.FileSystemManager.GetFolder(this.Context.Site, folder.Id);
      }

      if (folder != null)
      {
        viewModel.Folder = folder;

        PagingSettings settings = input.PagingSettings;

        if (settings == null)
        {
          settings = new()
          {
            PageSizes = [250, 500],
            PageSize = 500
          };
        }
        else
        {
          // we have to keep re-populating the page sizes, because they aren't the default, and available page sizes aren't sent back in the response
          settings.PageSizes = [250, 500];
        }

        viewModel.AllowedFileTypes = this.FileSystemOptions.AllowedFileTypes;

        Expression<Func<FileSystemItem, object>> sortExpression = viewModel.SelectedSortKey switch
        {
          SortOrders.Type => item => item is Folder ? "0:folder" : $"1:{item.FriendlyName(this.FileSystemOptions.AllowedFileTypes)}",
          SortOrders.ModifiedDate => item => item.DateModified,
          SortOrders.Size => item => item is Folder ? 0 : ((Nucleus.Abstractions.Models.FileSystem.File)item).Size,
          _ => item => item.Name // SortOrders.Name
        };

        PagedResult<FileSystemItem> fileSystemItems = await this.FileSystemManager.ListFolder(this.Context.Site, folder.Id, HttpContext.User, "", settings, sortExpression, viewModel.SelectedSortDescending);

        viewModel.PagingSettings = fileSystemItems;
        viewModel.Items = fileSystemItems.Items.Select(item => new FileSystemItemView(item)).ToList();

        // get data for breadcrumb navigation
        Folder ancestor = viewModel.Folder;
        while (ancestor != null && ancestor.Id != Guid.Empty)
        {
          viewModel.Ancestors.Add(ancestor);
          if (ancestor.Parent == null || ancestor.Parent.Id == Guid.Empty || ancestor.Parent.Id == ancestor.Id)
          {
            break;
          }
          ancestor = await this.FileSystemManager.GetFolder(this.Context.Site, ancestor.Parent.Id);
        }
        viewModel.Ancestors.Reverse();

        viewModel.EnableDelete =
          fileSystemItems.Items.Where(item => item.Capabilities.CanDelete).Any();

        viewModel.EnableRename =
          fileSystemItems.Items.Where(item => item.Capabilities.CanRename).Any();
      }
    }


    // https://stackoverflow.com/questions/16816184/mvc-crazy-property-lose-its-value-does-html-hiddenfor-bug
    // https://stackoverflow.com/questions/594600/possible-bug-in-asp-net-mvc-with-form-values-being-replaced/30698787#30698787
    // https://newbedev.com/possible-bug-in-asp-net-mvc-with-form-values-being-replaced
    ModelState.Clear();

    // Remember the current folder for 10 minutes.  This cookie is checked/read in Index().
    ControllerContext.HttpContext.Response.Cookies.Delete(CURRENT_FOLDER_COOKIE_NAME);
    ControllerContext.HttpContext.Response.Cookies.Append(CURRENT_FOLDER_COOKIE_NAME, viewModel.Folder.Id.ToString(), new CookieOptions()
    {
      Expires = DateTime.UtcNow.AddMinutes(10),
      HttpOnly = true,
      Path = "/",
      Secure = ControllerContext.HttpContext.Request.IsHttps,
      SameSite = SameSiteMode.Strict
    });

    return viewModel;
  }

  private async Task<ViewModels.FileSystem> BuildViewModel(ViewModels.FileSystem viewModel, Boolean getPermissions)
  {
    if (!String.IsNullOrEmpty(viewModel.SelectedProviderKey))
    {
      if (getPermissions)
      {
        viewModel.Folder = await this.FileSystemManager.GetFolder(this.Context.Site, viewModel.Folder.Id);
      }
    }

    viewModel.AvailableFolderRoles = await GetAvailableRoles(viewModel.Folder?.Permissions);

    viewModel.FolderPermissionTypes = await this.FileSystemManager.ListFolderPermissionTypes();
    viewModel.FolderPermissions = viewModel.Folder.Permissions.ToPermissionsList(this.Context.Site);

    Folder parentFolder = await this.FileSystemManager.ListFolder(this.Context.Site, viewModel.Folder.Id, "");
    viewModel.DisableCopyFolderPermissions = viewModel.DisableCopyFolderPermissions || parentFolder.Folders?.Count == 0;

    return viewModel;
  }

  private int SiteRolesSortOrder(Role role)
  {
    if (this.Context.Site.AllUsersRole.Equals(role))
    {
      return 1;
    }

    if (this.Context.Site.AnonymousUsersRole.Equals(role))
    {
      return 2;
    }

    if (this.Context.Site.RegisteredUsersRole.Equals(role))
    {
      return 3;
    }

    if (this.Context.Site.AdministratorsRole.Equals(role))
    {
      return 4;
    }

    if (role.Name == "-")
    {
      return 5;
    }

    return 1000;
  }

  private async Task<IEnumerable<SelectListItem>> GetAvailableRoles(List<Permission> existingPermissions)
  {
    IEnumerable<Role> availableRoles = (await this.RoleManager.List(this.Context.Site)).Where
    (
      role => role.Id != this.Context.Site.AdministratorsRole?.Id && (existingPermissions == null || !existingPermissions.Where(item => item.Role.Id == role.Id).Any())
    )
    .OrderBy(role => SiteRolesSortOrder(role))
    .ThenBy(role => role.Name);

    IEnumerable<string> roleGroups = availableRoles
      .Where(role => role.RoleGroup != null)
      .Select(role => role.RoleGroup.Name)
      .Distinct()
      .OrderBy(name => name);

    Dictionary<string, SelectListGroup> groups = roleGroups.ToDictionary(name => name, name => new SelectListGroup() { Name = name });

    return availableRoles.Select(role => new SelectListItem(role.Name + (role.Type.HasFlag(Role.RoleType.Disabled) ? " - [this Role has been disabled]" : ""), role.Id.ToString())
    {
      Group = groups.Where(group => role.RoleGroup != null && role.RoleGroup.Name == group.Key).FirstOrDefault().Value
    })
    .OrderBy(selectListItem => selectListItem.Group?.Name);
  }

  private async Task<ViewModels.FileSystemDelete> BuildDeleteViewModel(ViewModels.FileSystem viewModel)
  {
    IEnumerable<FileSystemItem> selectedFolders = viewModel.Items
     .Where(viewItem => viewItem.Item.IsSelected && viewItem.TypeName == typeof(Folder).AssemblyQualifiedName)
     .Select(viewItem => viewItem.Item);

    IEnumerable<FileSystemItem> selectedFiles = viewModel.Items
      .Where(viewItem => viewItem.Item.IsSelected && viewItem.TypeName == typeof(Nucleus.Abstractions.Models.FileSystem.File).AssemblyQualifiedName)
      .Select(viewItem => viewItem.Item);


    ViewModels.FileSystemDelete results = new()
    {
      Folder = viewModel.Folder,
      SelectedFolders = [],
      SelectedFiles = []
    };

    foreach (FileSystemItem folder in selectedFolders)
    {
      Folder item = await this.FileSystemManager.GetFolder(this.Context.Site, folder.Id);
      item.IsSelected = true;

      results.SelectedFolders.Add(item);
    }

    foreach (FileSystemItem file in selectedFiles)
    {
      Nucleus.Abstractions.Models.FileSystem.File item = await this.FileSystemManager.GetFile(this.Context.Site, file.Id);
      item.IsSelected = true;
      results.SelectedFiles.Add(item);
    }

    return results;
  }

  private async Task<ViewModels.FileSystemCreateFolder> BuildCreateFolderViewModel(Folder folder)
  {
    ViewModels.FileSystemCreateFolder viewModel = new()
    {
      Folder = await this.FileSystemManager.GetFolder(this.Context.Site, folder.Id)
    };

    return viewModel;
  }

  private async Task<SearchQuery> BuildSearchQuery(string searchTerm, Nucleus.Abstractions.Models.Paging.PagingSettings pagingSettings)
  {
    SearchQuery searchQuery = new()
    {
      Site = this.Context.Site,
      SearchTerm = searchTerm,
      PagingSettings = pagingSettings,
      Options = SearchQuery.QueryOptions.None
    };

    List<Role> roles = [this.Context.Site.AllUsersRole];

    if (HttpContext.User.IsSiteAdmin(this.Context.Site))
    {
      roles = null;  // roles=null means don't filter results by role
    }
    else if (HttpContext.User.IsAnonymous())
    {
      roles.Add(this.Context.Site.AnonymousUsersRole);
    }
    else
    {
      roles.AddRange((await this.UserManager.Get(this.Context.Site, HttpContext.User.GetUserId()))?.Roles);
    }

    searchQuery.Roles = roles;

    searchQuery.IncludedScopes = [Folder.URN, Abstractions.Models.FileSystem.File.URN];

    return searchQuery;
  }

}
