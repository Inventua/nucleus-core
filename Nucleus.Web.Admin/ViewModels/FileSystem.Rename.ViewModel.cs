using Nucleus.Abstractions.Models.FileSystem;

namespace Nucleus.Web.Admin.ViewModels;

public class FileSystemRename
{
  public Folder Folder { get; set; } = new();
  public Guid SelectedItemId { get; set; }

  public string SelectedItemName { get; set; }
}
