using Nucleus.Abstractions.Models.FileSystem;

namespace Nucleus.Extensions.SharePointFileSystemProvider;

internal class FileSystemCapabilities
{

  internal static FileSystemItemCapabilities Root = new()
  {
    CanHaveFolders = false,
    CanStoreFiles = false,
    CanRename = false,
    CanDelete = false
  };


  internal static FileSystemItemCapabilities Site = new()
  {
    CanHaveFolders = false,
    CanStoreFiles = false,
    CanRename = false,
    CanDelete = false
  };

  internal static FileSystemItemCapabilities Drive = new()
  {
    CanHaveFolders = true,
    CanStoreFiles = true,
    CanRename = false,
    CanDelete = false
  };

  internal static FileSystemItemCapabilities Folder = new()
  {
    CanStoreFiles = true,
    CanRename = true,
    CanDelete = true,
    CanDirectLink = false
  };

  internal static FileSystemItemCapabilities File = new()
  {
    CanStoreFiles = false,
    CanRename = true,
    CanDelete = true,

    // The Graph API/Sharepoint can return an attribute called @microsoft.graph.downloadUrl, but 
    // this does not behave the same way as SAS URLs in Azure Blob Storage.  It is a short-lived URL
    // that expires after a few minutes, so it is not useful for our purposes. Also it returns 
    // content-disposition:attachment which forces a download rather than allowing the browser to
    // display the file inline.
    // When we specify CanDirectLink = false, the Nucleus file system provider will generate a URL
    // to the FileController Index action which will act as an intermediary to stream the file from
    // SharePoint to the browser.
    CanDirectLink = false 
  };
}
