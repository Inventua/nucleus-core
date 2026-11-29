using Microsoft.AspNetCore.Mvc.Rendering;
using Nucleus.Abstractions.FileSystemProviders;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Configuration;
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

  //public List<Folder> Folders { get; set; } = [];

  public enum SortOrders
  {
    Name,
    Type,
    ModifiedDate, 
    Size
  }

  public SortOrders SelectedSortKey { get; set; } = SortOrders.Type;

  public Boolean SelectedSortDescending { get; set; }

  //public List<Nucleus.Abstractions.Models.FileSystem.File> Files { get; set; } = [];

  public List<FileSystemItemView> Items { get; set; } = [];

  public Guid SelectedFileId { get; set; }

  public List<Folder> Ancestors { get; set; } = [];

  public FileSystemItem SelectedItem { get; set; }
  public string TypeName => SelectedItem?.GetType().AssemblyQualifiedName;

  public Guid SelectedFolderRoleId { get; set; }

  public IEnumerable<SelectListItem> AvailableFolderRoles { get; set; }

  public List<PermissionType> FolderPermissionTypes { get; set; }

  public PermissionsList FolderPermissions { get; set; } = [];

  public Boolean EnableDelete { get; set; }

  public Boolean EnableRename { get; set; }

  public Boolean DisableCopyFolderPermissions { get; set; }

  public string SearchTerm { get; set; }

  public List<AllowedFileType> AllowedFileTypes { get; set; }

  public class FileSystemItemView
  {
    public FileSystemItem Item { get; set; }
    public string TypeName { get; set; }

    public FileSystemItemView() { }

    public FileSystemItemView( FileSystemItem item)
    {
      this.Item = item;
      this.TypeName = item.GetType().AssemblyQualifiedName;
    }
  }
}
