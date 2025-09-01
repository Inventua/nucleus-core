using Microsoft.AspNetCore.Mvc.Rendering;
using Nucleus.Abstractions.FileSystemProviders;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.FileSystem;
using Nucleus.Abstractions.Models.Paging;
using Nucleus.Abstractions.Models.Permissions;

namespace Nucleus.Web.Admin.ViewModels;

public class FileSystem
{
  public string ErrorMessage { get; set; }

  public string SelectedProviderKey { get; set; }

  public string NewFolder { get; set; }

  public IReadOnlyList<FileSystemProviderInfo> Providers { get; set; }
  public Folder Folder { get; set; } = new();

  public PagingSettings PagingSettings { get; set; }

  public List<Folder> Folders { get; set; } = [];

  public List<Nucleus.Abstractions.Models.FileSystem.File> Files { get; set; } = [];

  public Guid SelectedFileId { get; set; }

  public List<Folder> Ancestors { get; set; } = [];

  public FileSystemItem SelectedItem { get; set; }

  public Guid SelectedFolderRoleId { get; set; }

  public IEnumerable<SelectListItem> AvailableFolderRoles { get; set; }

  public List<PermissionType> FolderPermissionTypes { get; set; }

  public PermissionsList FolderPermissions { get; set; } = [];

  public Boolean EnableDelete { get; set; }

  public Boolean EnableRename { get; set; }

  public Boolean DisableCopyFolderPermissions { get; set; }

  public string SearchTerm { get; set; }
}
