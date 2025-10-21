using Nucleus.Abstractions.Models.FileSystem;

namespace Nucleus.Extensions.GoogleStorageCloudFileSystemProvider;

internal class FileSystemCapabilities
{
  internal static FileSystemItemCapabilities Root = new()
  {
    CanHaveFolders = false,
    CanStoreFiles = false,
    CanRename = false,
    CanDelete = false
  };

  internal static FileSystemItemCapabilities Bucket = new()
  {
    CanStoreFiles = true,
    CanRename = false,
    CanDelete = false
  };

  internal static FileSystemItemCapabilities Folder = new()
  {
    CanStoreFiles = true,
    CanRename = false,
    CanDelete = true
  };

  internal static FileSystemItemCapabilities File = new()
  {
    CanStoreFiles = false,
    CanRename = false,
    CanDelete = true,
    CanDirectLink = true
  };
}
