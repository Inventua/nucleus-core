using Nucleus.Abstractions.Models.FileSystem;

namespace Nucleus.Web.Admin.ViewModels;

public class FileSystemDelete
{
  public Folder Folder { get; set; } = new();
  public List<Folder> SelectedFolders { get; set; }
  public List<Nucleus.Abstractions.Models.FileSystem.File> SelectedFiles { get; set; }

}
