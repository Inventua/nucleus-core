using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using Azure.Identity;
using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.Extensions.Configuration;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using Microsoft.IdentityModel.Tokens;

namespace Nucleus.Extensions.SharePointFileSystemProvider;

public class FileSystemProvider : Abstractions.FileSystemProviders.FileSystemProvider
{
  private FileSystemProviderOptions Options { get; } = new();

  private static readonly string[] SCOPES = ["https://graph.microsoft.com/.default"];

  /// <summary>
  /// These are sites that we want to exclude from the list of sites available to the user. This list is from
  /// https://learn.microsoft.com/en-us/sharepoint/manage-sites-in-new-admin-center
  /// </summary>
  private static readonly List<string> SPECIAL_SITE_PREFIXES = [
      "/sites/appCatalog",              // 
      "/sites/ContentTypeHub",          // Content hub host
      "/sites/CompliancePolicyCenter",  // Policy center
      "/portal/hub",                    // PointPublishing hub
      "/search",                        // Search site
      "/personal/"                      // OneDrive sites
    ];

  public FileSystemProvider()
  {
    this.Capabilities = new()
    {
      SupportsSiteHomeDirectory = false
    };
  }

  private GraphServiceClient GetClient()
  {
    // https://learn.microsoft.com/en-us/graph/sdks/create-client?tabs=csharp

    if (!String.IsNullOrEmpty(this.Options.ClientSecret))
    {
      return new GraphServiceClient(BuildClientSecretCredential(), SCOPES);
    }
    else if (!String.IsNullOrEmpty(this.Options.Certificate))
    {
      return new GraphServiceClient(BuildCertificateCredential(), SCOPES);
    }

    throw new InvalidOperationException("Neither client secret or certificate have been set.");
  }

  private ClientSecretCredential BuildClientSecretCredential()
  {
    return new ClientSecretCredential
    (
      tenantId: this.Options.TenantId,
      clientId: this.Options.ClientId,
      clientSecret: this.Options.ClientSecret,
      options: new()
      {
        AuthorityHost = String.IsNullOrEmpty(this.Options.CloudUrl) ? Azure.Identity.AzureAuthorityHosts.AzurePublicCloud : new(this.Options.CloudUrl)
      }
    );
  }

  private ClientCertificateCredential BuildCertificateCredential()
  {
    var clientCertificate = X509CertificateLoader.LoadPkcs12FromFile(this.Options.Certificate, this.Options.CertificatePassword);
    return new ClientCertificateCredential
    (
      tenantId: this.Options.TenantId,
      clientId: this.Options.ClientId,
      clientCertificate: clientCertificate,
      options: new()
      {
        AuthorityHost = String.IsNullOrEmpty(this.Options.CloudUrl) ? Azure.Identity.AzureAuthorityHosts.AzurePublicCloud : new(this.Options.CloudUrl)
      }
    );
  }

  public override void Configure(IConfigurationSection configSection, string homeDirectory)
  {
    configSection.Bind(this.Options);
  }

  public override async Task<Abstractions.Models.FileSystem.Folder> CreateFolder(string parentPath, string newFolder)
  {
    PathUri pathUri = new(parentPath, true);
    GraphServiceClient client = GetClient();

    DriveItem folder = new()
    {
      Name = newFolder,
      Folder = new Folder(),
      AdditionalData = new System.Collections.Generic.Dictionary<string, object>()
      {
        {"@microsoft.graph.conflictBehavior", "fail" }
      }
    };

    Site site = await client.Sites[pathUri.SiteId].GetAsync();
    Drive drive = await client.Drives[pathUri.DriveId].GetAsync();

    if (pathUri.PathUriType == PathUri.PathUriTypes.Drive)
    {
      DriveItem newDriveItem = await client.Drives[pathUri.DriveId]
        .Items["root"]
        .Children
        .PostAsync(folder);

      PathUri parent = new(pathUri.SiteId, pathUri.DriveId);

      return BuildFolder(site, drive, parent, newDriveItem);
    }
    else if (pathUri.PathUriType == PathUri.PathUriTypes.Folder)
    {
      DriveItem newDriveItem = await client.Drives[pathUri.DriveId]
        .Items["root"]
        .ItemWithPath(pathUri.FolderPath)
        .Children
        .PostAsync(folder);

      //PathUri parent = new(pathUri.SiteId, pathUri.DriveId, folder.ParentReference.Id);
      PathUri parent = new(pathUri.SiteId, pathUri.DriveId, GetParentPath(drive, folder));
      
      return BuildFolder(site, drive, parent, newDriveItem);
    }
    else
    {
      throw new InvalidOperationException($"Path is not a folder or drive: '{parentPath}'");
    }
  }

  public override async Task DeleteFolder(string path, bool recursive)
  {
    PathUri pathUri = new(path, true);
    GraphServiceClient client = GetClient();

    if (pathUri.PathUriType != PathUri.PathUriTypes.Folder)
    {
      throw new InvalidOperationException($"Path is not a folder: {path}");
    }
    else
    {
      await client.Drives[pathUri.DriveId]
        .Root
        .ItemWithPath(pathUri.FolderPath)
        .DeleteAsync();
    }
  }

  public override async Task<Abstractions.Models.FileSystem.Folder> RenameFolder(string path, string newName)
  {
    PathUri pathUri = new(path, true);
    GraphServiceClient client = GetClient();

    if (pathUri.PathUriType != PathUri.PathUriTypes.Folder)
    {
      throw new InvalidOperationException($"Path is not a Folder: {path}");
    }
    else
    {
      Site site = await client.Sites[pathUri.SiteId].GetAsync();
      Drive drive = await client.Drives[pathUri.DriveId].GetAsync();
      PathUri parent = new(pathUri.SiteId, pathUri.DriveId, pathUri.FolderPath);

      DriveItem patch = new() { Name = newName };

      DriveItem folder = await client.Drives[pathUri.DriveId]
        .Root
         .ItemWithPath(pathUri.FolderPath)
         .PatchAsync(patch);

      return BuildFolder(site, drive, parent, folder);
    }
  }

  public override async Task<Abstractions.Models.FileSystem.Folder> ListFolder(string path)
  {
    return await ListFolder(path, "");
  }

  public override async Task<Abstractions.Models.FileSystem.Folder> ListFolder(string path, string pattern)
  {
    PathUri pathUri = new(path, true);
    Abstractions.Models.FileSystem.Folder folder = await GetFolder(path);

    GraphServiceClient client = GetClient();

    switch (pathUri.PathUriType)
    {
      case PathUri.PathUriTypes.Root:
      {
        // root level - list sites
        SiteCollectionResponse sites = await client.Sites.GetAsync((options) =>
        {
          options.QueryParameters.Select = ["Id", "Name", "DisplayName", "WebUrl"];
        });

        foreach (Site site in sites.Value.Where(site => !String.IsNullOrEmpty(site.DisplayName)))
        {
          if (IsActive(site))
          {
            folder.Folders.Add(BuildFolder(site));
          }
        }

        break;
      }
      case PathUri.PathUriTypes.Site:
      {
        // list drives
        Site site = await client.Sites[pathUri.SiteId].GetAsync();
        DriveCollectionResponse drives = await client.Sites[pathUri.SiteId].Drives.GetAsync();
        foreach (Drive drive in drives.Value)
        {
          folder.Folders.Add(BuildFolder(site, drive));
        }

        break;
      }
      case PathUri.PathUriTypes.Drive:
      {
        // list top level files and folders
        Site site = await client.Sites[pathUri.SiteId].GetAsync();
        Drive drive = await client.Drives[pathUri.DriveId].GetAsync();
        PathUri parent = new(pathUri.SiteId, pathUri.DriveId);

        DriveItemCollectionResponse items = await ListFolder(client, pathUri);
        //await client.Drives[pathUri.DriveId]
        //  .Items["root"]
        //  .Children
        //  .GetAsync();

        PageIterator<DriveItem, DriveItemCollectionResponse> pageIterator = PageIterator<DriveItem, DriveItemCollectionResponse>.CreatePageIterator(
          client,
          items,
          (item) =>
          {
            if (item.Folder != null)
            {
              folder.Folders.Add(BuildFolder(site, drive, parent, item));
            }
            else if (item.File != null)
            {
              folder.Files.Add(BuildFile(site, drive, item));
            }

            return true; // Return true to continue iterating, false to stop
          });

        await pageIterator.IterateAsync();

        break;
      }

      case PathUri.PathUriTypes.Folder:
      {
        // folder - list files and subfolders
        Site site = await client.Sites[pathUri.SiteId].GetAsync();
        Drive drive = await client.Drives[pathUri.DriveId].GetAsync();
        PathUri parent = new(pathUri.SiteId, pathUri.DriveId, pathUri.FolderPath);

        DriveItemCollectionResponse items = await ListFolder(client, pathUri);
        //if (String.IsNullOrEmpty(pathUri.FolderPath))
        //{
        //  items = await client.Drives[pathUri.DriveId]
        //    .Items["root"]
        //    .Children
        //    .GetAsync();
        //}
        //else
        //{
        //  items = await client.Drives[pathUri.DriveId]
        //    .Root
        //    .ItemWithPath(pathUri.FolderPath)
        //    .Children
        //    .GetAsync();
        //}

        PageIterator<DriveItem, DriveItemCollectionResponse> pageIterator = PageIterator<DriveItem, DriveItemCollectionResponse>.CreatePageIterator(
          client,
          items,
          (item) =>
          {
            if (item.Folder != null)
            {
              folder.Folders.Add(BuildFolder(site, drive, parent, item));
            }
            else if (item.File != null)
            {
              folder.Files.Add(BuildFile(site, drive, item));
            }

            return true; //continue iterating
          });

        await pageIterator.IterateAsync();

        break;
      }
    }

    return folder;
  }

  private static async Task<DriveItemCollectionResponse> ListFolder(GraphServiceClient client, PathUri pathUri)
  {
    switch (pathUri.PathUriType)
    {
      case PathUri.PathUriTypes.Drive:
        return await client.Drives[pathUri.DriveId]
           .Items["root"]
           .Children
           .GetAsync();

      case PathUri.PathUriTypes.Folder:
        if (String.IsNullOrEmpty(pathUri.FolderPath) || pathUri.IsTopLevelPath())
        {
          return await client.Drives[pathUri.DriveId]
            .Items["root"]
            .Children
            .GetAsync();
        }
        else
        {
          return await client.Drives[pathUri.DriveId]
            .Root
            .ItemWithPath(pathUri.FolderPath)
            .Children
            .GetAsync();
        }
    }

    throw new InvalidOperationException($"Path is not a folder or drive: '{pathUri.FullPath}'");
  }

  private static Boolean IsActive(Site site)
  {
    if (String.IsNullOrEmpty(site.WebUrl)) return false;

    Uri webUri = new(site.WebUrl);
    // filter out sites that are not active.
    if (SPECIAL_SITE_PREFIXES.Any(specialUrl => webUri.LocalPath.StartsWith(specialUrl, StringComparison.OrdinalIgnoreCase)))
    {
      return false;
    }
    return true;
  }

  public override async Task<Abstractions.Models.FileSystem.Folder> GetFolder(string path)
  {
    PathUri pathUri = new(path, true);
    GraphServiceClient client = GetClient();

    try
    {
      switch (pathUri.PathUriType)
      {
        case PathUri.PathUriTypes.Root:
          return BuildRootFolder();

        case PathUri.PathUriTypes.Site:
        {
          Site site = await client.Sites[pathUri.SiteId].GetAsync();

          return BuildFolder(site);
        }
        case PathUri.PathUriTypes.Drive:
        {
          Site site = await client.Sites[pathUri.SiteId].GetAsync();
          Drive drive = await client.Drives[pathUri.DriveId].GetAsync();

          return BuildFolder(site, drive);
        }
        case PathUri.PathUriTypes.Folder:
        {
          Site site = await client.Sites[pathUri.SiteId].GetAsync();
          Drive drive = await client.Drives[pathUri.DriveId].GetAsync();

          DriveItem folder;

          if (String.IsNullOrEmpty(pathUri.FolderPath) || pathUri.IsTopLevelPath())
          {
            return BuildFolder(site, drive);
            //folder = await client.Drives[pathUri.DriveId]
            //  .Root
            //  .GetAsync();
          }
          else
          {
            folder = await client.Drives[pathUri.DriveId]
              .Root
              .ItemWithPath(pathUri.FolderPath)
              .GetAsync();

          }

          //PathUri parent = new(pathUri.SiteId, pathUri.DriveId, folder.ParentReference.Id);
          PathUri parent = new(pathUri.SiteId, pathUri.DriveId, GetParentPath(drive, folder));
          return BuildFolder(site, drive, parent, folder);
        }
        default:
          throw new InvalidOperationException($"Invalid PathUriType {pathUri.PathUriType}.");
      }
    }
    catch (Exception ex)
    {
      // todo
      throw;
    }
  }

  public override async Task<Abstractions.Models.FileSystem.File> GetFile(string path)
  {
    PathUri pathUri = new(path, true);
    GraphServiceClient client = GetClient();

    if (pathUri.PathUriType != PathUri.PathUriTypes.File)
    {
      throw new InvalidOperationException($"Path is not a file: {path}");
    }
    else
    {
      Site site = await client.Sites[pathUri.SiteId].GetAsync();
      Drive drive = await client.Drives[pathUri.DriveId].GetAsync();
            
      DriveItem file = await client.Drives[pathUri.DriveId]
        .Items[pathUri.FileId]
        .GetAsync();
       
      return BuildFile(site, drive, file);
    }
  }

  public override async Task<Uri> GetFileDirectUrl(string path, DateTime expiresOn)
  {
    // We have an implementation here, but it will not be called because we set CanDirectLink = false
    // in all cases.

    // The Graph API/Sharepoint can return an attribute called @microsoft.graph.downloadUrl, but 
    // this does not behave the same way as SAS URLs in Azure Blob Storage.  It is a short-lived URL
    // that expires after a few minutes, so it is not useful for our purposes. Also it returns 
    // content-disposition:attachment which forces a download rather than allowing the browser to
    // display the file inline.
    // When we specify CanDirectLink = false, the Nucleus file system provider will generate a URL
    // to the FileController Index action which will act as an intermediary to stream the file from
    // SharePoint to the browser.

    PathUri pathUri = new(path, true);
    GraphServiceClient client = GetClient();

    if (pathUri.PathUriType != PathUri.PathUriTypes.File)
    {
      throw new InvalidOperationException($"Path is not a file: {path}");
    }
    else
    {
      // retrieve a direct download URL
      DriveItem file = await client.Drives[pathUri.DriveId]
        .Items[pathUri.FileId]
        .GetAsync((options) =>
        {
          options.QueryParameters.Select = ["@microsoft.graph.downloadUrl"];
        });

      return new(file.AdditionalData["@microsoft.graph.downloadUrl"].ToString());
    }
  }

  public override async Task<Stream> GetFileContents(string path)
  {
    PathUri pathUri = new(path, true);
    GraphServiceClient client = GetClient();

    if (pathUri.PathUriType != PathUri.PathUriTypes.File)
    {
      throw new InvalidOperationException($"Path is not a file: {path}");
    }
    else
    {
      return await client.Drives[pathUri.DriveId]
        .Items[pathUri.FileId]
        .Content
        .GetAsync();
    }
  }

  public override async Task DeleteFile(string path)
  {
    PathUri pathUri = new(path, true);
    GraphServiceClient client = GetClient();

    if (pathUri.PathUriType != PathUri.PathUriTypes.File)
    {
      throw new InvalidOperationException($"Path is not a file: {path}");
    }
    else
    {
      await client.Drives[pathUri.DriveId]
        .Items[pathUri.FileId]
        .DeleteAsync();
    }
  }

  public override async Task<Abstractions.Models.FileSystem.File> RenameFile(string path, string newName)
  {
    PathUri pathUri = new(path, true);
    GraphServiceClient client = GetClient();

    if (pathUri.PathUriType != PathUri.PathUriTypes.File)
    {
      throw new InvalidOperationException($"Path is not a file: {path}");
    }
    else
    {
      Site site = await client.Sites[pathUri.SiteId].GetAsync();
      Drive drive = await client.Drives[pathUri.DriveId].GetAsync();

      DriveItem patch = new() { Name = newName };

      DriveItem file = await client.Drives[pathUri.DriveId]
         .Items[pathUri.FileId]
         .PatchAsync(patch);

      return BuildFile(site, drive, file);
    }
  }

  public override async Task<Abstractions.Models.FileSystem.File> SaveFile(string parentPath, string newFileName, Stream content, bool overwrite)
  {
    PathUri pathUri = new(parentPath, true);
    GraphServiceClient client = GetClient();

    Site site = await client.Sites[pathUri.SiteId].GetAsync();
    Drive drive = await client.Drives[pathUri.DriveId].GetAsync();

    if (pathUri.PathUriType == PathUri.PathUriTypes.Drive)
    {
      DriveItem file = await client.Drives[pathUri.DriveId]
        .Root
        .ItemWithPath(newFileName)
        .Content
        .PutAsync(content);

      return BuildFile(site, drive, file);
    }
    else if (pathUri.PathUriType == PathUri.PathUriTypes.Folder)
    {
      DriveItem folder = await client.Drives[pathUri.DriveId]
        .Root
        .ItemWithPath(pathUri.FolderPath)
        .GetAsync();

      DriveItem file = await client.Drives[pathUri.DriveId]
        .Root
        .ItemWithPath(pathUri.FolderPath)
        .ItemWithPath(newFileName)
        .Content
        .PutAsync(content);

      return BuildFile(site, drive, file);
    }
    else
    {
      throw new InvalidOperationException($"Path is not a folder or drive: '{parentPath}'");
    }
  }

  /// <summary>
  /// Build a folder object representing the top level ("root")
  /// </summary>
  /// <param name="site"></param>
  /// <returns></returns>
  private Abstractions.Models.FileSystem.Folder BuildRootFolder()
  {
    return new Abstractions.Models.FileSystem.Folder()
    {
      Provider = this.Key,
      Path = new PathUri().FullPath,
      Name = PathUri.TOP_LEVEL_PATH,
      Parent = null,
      Capabilities = FileSystemCapabilities.Root,
      FolderValidationRules = FileSystemValidationRules.Folder,
      FileValidationRules = FileSystemValidationRules.File
    };
  }

  /// <summary>
  /// Build a folder object representing the top level of a SharePoint Site.
  /// </summary>
  /// <param name="site"></param>
  /// <returns></returns>
  private Abstractions.Models.FileSystem.Folder BuildFolder(Site site)
  {
    return new Abstractions.Models.FileSystem.Folder()
    {
      Provider = this.Key,
      Path = new PathUri(site.Id).FullPath,
      Name = site.DisplayName,
      Parent = BuildRootFolder(),
      DateModified = site.LastModifiedDateTime.HasValue ? site.LastModifiedDateTime.Value.DateTime : DateTime.UtcNow,
      Capabilities = FileSystemCapabilities.Root,
      FolderValidationRules = FileSystemValidationRules.Folder,
      FileValidationRules = FileSystemValidationRules.File
    };
  }

  /// <summary>
  /// Build a folder object representing a SharePoint Drive (document library).
  /// </summary>
  /// <param name="site"></param>
  /// <param name="drive"></param>
  /// <returns></returns>
  private Abstractions.Models.FileSystem.Folder BuildFolder(Site site, Drive drive)
  {
    if (drive.Name == "root")
    {

    }
    return new Abstractions.Models.FileSystem.Folder()
    {
      Provider = this.Key,
      Path = new PathUri(site.Id, drive.Id).FullPath,
      Name = drive.Name,
      DateModified = drive.LastModifiedDateTime.HasValue ? drive.LastModifiedDateTime.Value.DateTime : DateTime.UtcNow,
      Parent = new() { Provider = this.Key, Path = new PathUri(site.Id).FullPath },

      Capabilities = FileSystemCapabilities.Drive,
      FolderValidationRules = FileSystemValidationRules.Folder,
      FileValidationRules = FileSystemValidationRules.File
    };
  }

  /// <summary>
  /// Build a folder object representing a SharePoint folder.
  /// </summary>
  /// <param name="site"></param>
  /// <param name="drive"></param>
  /// <param name="folder"></param>
  /// <returns></returns>
  private Abstractions.Models.FileSystem.Folder BuildFolder(Site site, Drive drive, PathUri parent, DriveItem folder)
  {
    // /drives/b!lARe7OQO70ido9sUTTOcVfJhcY4Tj6ZInmZq2nItHp-Xwo0pgfCWQKEGlQ3FJLx8/root:

    if (folder.Name == "root")
    {

    }
    //if (folder.Name == "root")
    //{
    //  return BuildFolder(site, drive);
    //  return new Abstractions.Models.FileSystem.Folder()
    //  {
    //    Provider = this.Key,
    //    Path = new PathUri(site.Id, drive.Id, PathUri.TOP_LEVEL_PATH).FullPath,
    //    Name = drive.Name,
    //    Parent = new() { Provider = this.Key, Path = parent.FullPath },
    //    DateModified = folder.LastModifiedDateTime.HasValue ? folder.LastModifiedDateTime.Value.DateTime : DateTime.UtcNow,
    //    Capabilities = FileSystemCapabilities.Folder,
    //    FolderValidationRules = FileSystemValidationRules.Folder,
    //    FileValidationRules = FileSystemValidationRules.File
    //  };
    //}

    //string path = $"{folder.ParentReference.Path}/{folder.Name}";

    //string rootPath = $"/drives/{drive.Id}/root:";
    //if (path.StartsWith(rootPath))
    //{
    //  path = path[rootPath.Length..];
    //}
    //if (String.IsNullOrEmpty(path))
    //{
    //  path = PathUri.TOP_LEVEL_PATH;
    //}
    string path = GetRelativePath(drive, folder);

    return new Abstractions.Models.FileSystem.Folder()
    {
      Provider = this.Key,
      Path = new PathUri(site.Id, drive.Id, path).FullPath,
      Name = folder.Name,
      Parent = new() { Provider = this.Key, Path = parent.FullPath },
      DateModified = folder.LastModifiedDateTime.HasValue ? folder.LastModifiedDateTime.Value.DateTime : DateTime.UtcNow,
      Capabilities = FileSystemCapabilities.Folder,
      FolderValidationRules = FileSystemValidationRules.Folder,
      FileValidationRules = FileSystemValidationRules.File
    };



  }

  /// <summary>
  /// Build a file object representing a SharePoint file.
  /// </summary>
  /// <param name="file"></param>
  /// <returns></returns>
  private Abstractions.Models.FileSystem.File BuildFile(Site site, Drive drive, DriveItem file)
  {
    return new Abstractions.Models.FileSystem.File()
    {
      Provider = this.Key,
      Path = new PathUri(site.Id, file.ParentReference.DriveId, GetParentPath(drive, file), file.Id).FullPath,
      DateModified = file.LastModifiedDateTime.HasValue ? file.LastModifiedDateTime.Value.DateTime : DateTime.UtcNow,
      Name = file.Name,
      Parent = new() { Provider = this.Key, Path = new PathUri(site.Id, file.ParentReference.DriveId, GetParentPath(drive, file)).FullPath },
      Capabilities = FileSystemCapabilities.File
    };
  }

  private string GetRelativePath(Drive drive, DriveItem folder)
  {
    string path = $"{folder.ParentReference.Path}/{folder.Name}";

    string rootPath = $"/drives/{drive.Id}/root:";
    if (path.StartsWith(rootPath))
    {
      path = path[rootPath.Length..];
    }
    if (String.IsNullOrEmpty(path))
    {
      path = PathUri.TOP_LEVEL_PATH;
    }

    return path;
  }

  private string GetParentPath(Drive drive, DriveItem folder)
  {
    string path = $"{folder.ParentReference.Path}";

    string rootPath = $"/drives/{drive.Id}/root:";
    if (path.StartsWith(rootPath))
    {
      path = path[rootPath.Length..];
    }
    if (String.IsNullOrEmpty(path))
    {
      path = PathUri.TOP_LEVEL_PATH;
    }

    return path;
  }
}
