using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Nucleus.Abstractions.Models.FileSystem;
using Microsoft.Graph;
using Nucleus.Abstractions;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Graph.Models;
using Azure.Identity;
using Azure.Core;
using SkiaSharp;

namespace Nucleus.Extensions.SharePointFileSystemProvider;

public class FileSystemProvider : Abstractions.FileSystemProviders.FileSystemProvider
{
  private FileSystemProviderOptions Options { get; } = new();

  private static readonly string[] SCOPES = ["https://graph.microsoft.com/.default"];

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

    // client secret
    ClientSecretCredentialOptions options = new()
    {
      AuthorityHost = Azure.Identity.AzureAuthorityHosts.AzurePublicCloud
    };

    ClientSecretCredential clientSecretCredential = new
    (
      tenantId: this.Options.TenantId,
      clientId: this.Options.ClientId,
      clientSecret: this.Options.ClientSecret,
      options: options
    );

    GraphServiceClient client = new GraphServiceClient(clientSecretCredential, SCOPES);

    var test = clientSecretCredential.GetToken(new TokenRequestContext(new[] { "https://graph.microsoft.com/.default" }));


    //// client certificate
    //var clientCertificate = X509CertificateLoader.LoadPkcs12FromFile("I:\\Product Management\\Nucleus\\Certificates\\Inventua\\Inventua.pfx",null);

    //ClientCertificateCredentialOptions options = new()
    //{
    //  AuthorityHost = AzureAuthorityHosts.AzurePublicCloud,
    //};
    //ClientCertificateCredential clientCertCredential = new
    //(
    //  tenantId: this.Options.TenantId,
    //  clientId: this.Options.ClientId,
    //  clientCertificate: clientCertificate,
    //  options: options
    //);
    //GraphServiceClient client = new GraphServiceClient(clientCertCredential, SCOPES);

    //var test = clientCertCredential.GetToken(new TokenRequestContext(new[] { "https://graph.microsoft.com/.default" }));



    // workload identity
    //TokenCredential defaultAzureCredential = new WorkloadIdentityCredential(
    //            new WorkloadIdentityCredentialOptions { TenantId = this.Options.TenantId, ClientId = this.Options.ClientId }
    //        );
    //GraphServiceClient client = new GraphServiceClient(defaultAzureCredential);

    return client;
  }

  public override void Configure(IConfigurationSection configSection, string homeDirectory)
  {
    configSection.Bind(this.Options);
  }

  public override Task<Abstractions.Models.FileSystem.Folder> CreateFolder(string parentPath, string newFolder)
  {
    throw new NotImplementedException();
  }

  public override Task DeleteFolder(string path, bool recursive)
  {
    throw new NotImplementedException();
  }

  public override Task<Abstractions.Models.FileSystem.Folder> RenameFolder(string path, string newName)
  {
    throw new NotImplementedException();
  }

  public override async Task<Abstractions.Models.FileSystem.Folder> ListFolder(string path)
  {
    return await ListFolder(path, "");
  }

  public override async Task<Abstractions.Models.FileSystem.Folder> ListFolder(string path, string pattern)
  {
    PathUri pathUri = new(path, true);
    Abstractions.Models.FileSystem.Folder folder = await GetFolder(path); // BuildFolder(pathUri);

    GraphServiceClient client = GetClient();

    switch (pathUri.PathUriType)
    {
      case PathUri.PathUriTypes.Root:
      {
        // root level - list sites
        SiteCollectionResponse sites = await client.Sites.GetAsync((options) =>
        {
          options.QueryParameters.Select = ["Id", "Name", "DisplayName", "WebUrl"];
          //options.QueryParameters.Expand = ["Drives"]; // does not work
        });

        foreach (Microsoft.Graph.Models.Site site in sites.Value.Where(site => !String.IsNullOrEmpty(site.DisplayName)))
        {
          folder.Folders.Add(BuildFolder(site));
        }

        break;
      }
      case PathUri.PathUriTypes.Site:
      {
        // list drives
        Microsoft.Graph.Models.Site site = await client.Sites[pathUri.SiteId].GetAsync();
        Microsoft.Graph.Models.DriveCollectionResponse drives = await client.Sites[pathUri.SiteId].Drives.GetAsync();
        foreach (Microsoft.Graph.Models.Drive drive in drives.Value)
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

        DriveItem rootFolder = await client.Drives[pathUri.DriveId].Root.GetAsync((options) =>
        {
          options.QueryParameters.Expand = new[] { "children" };
        });

        // Use the 'children' property of the returned DriveItem to iterate over the child items:
        foreach (var item in rootFolder.Children)
        {
          if (item.Folder != null)
          {
            folder.Folders.Add(BuildFolder(site, drive, item));
          }
          else if (item.File != null)
          {
            folder.Files.Add(BuildFile(site, drive, item));
          }
        }

        break;
      }
      case PathUri.PathUriTypes.Folder:
      {
        // folder - list files and subfolders
        Site site = await client.Sites[pathUri.SiteId].GetAsync();
        Drive drive = await client.Drives[pathUri.DriveId].GetAsync();

        Microsoft.Graph.Models.DriveItemCollectionResponse items = await client.Drives[pathUri.DriveId]
          .Items[pathUri.FolderId]
          .Children
          .GetAsync();

        foreach (Microsoft.Graph.Models.DriveItem item in items.Value)
        {
          if (item.Folder != null)
          {
            folder.Folders.Add(BuildFolder(site, drive, item));
          }
          else if (item.File != null)
          {
            folder.Files.Add(BuildFile(site, drive, item));
          }
        }
        break;
      }
    }

    return folder;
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
          return BuildFolder
          (
          site,
          (await client.Drives[pathUri.DriveId].GetAsync((options) =>
          {
            //options.QueryParameters.Filter = $"webUrl eq '{pathUri.DriveId}'";
            //options.QueryParameters.Select = ["Id", "Name", "DisplayName", "WebUrl"];
          }))
          );
        }
        case PathUri.PathUriTypes.Folder:
        {
          Site site = await client.Sites[pathUri.SiteId].GetAsync();
          Drive drive = await client.Drives[pathUri.DriveId].GetAsync();
          DriveItem folder = await client.Drives[pathUri.DriveId].Items[pathUri.FolderId].GetAsync();

          return BuildFolder(site, drive, folder);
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
      DriveItem file = await client.Drives[pathUri.DriveId].Items[pathUri.FileId].GetAsync();

      return BuildFile(site, drive, file);
    }
  }

  public override Task<Uri> GetFileDirectUrl(string path, DateTime expiresOn)
  {
    throw new NotImplementedException();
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

  public override Task DeleteFile(string path)
  {
    PathUri pathUri = new(path, true);
    GraphServiceClient client = GetClient();

    if (pathUri.PathUriType != PathUri.PathUriTypes.File)
    {
      throw new InvalidOperationException($"Path is not a file: {path}");
    }
    else
    {
      return client.Drives[pathUri.DriveId]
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

      client.Drives[pathUri.DriveId]
        .Items[pathUri.FileId]
        .ToPatchRequestInformation(new DriveItem
        {
          Name = newName
        });

      return BuildFile(site, drive, await client.Drives[pathUri.DriveId]
        .Items[pathUri.FileId]
        .GetAsync());
    }
  }

  public override async Task<Abstractions.Models.FileSystem.File> SaveFile(string parentPath, string newFileName, Stream content, bool overwrite)
  {
    PathUri pathUri = new(parentPath, true);
    GraphServiceClient client = GetClient();

    Site site = await client.Sites[pathUri.SiteId].GetAsync();
    Drive drive = await client.Drives[pathUri.DriveId].GetAsync();
    DriveItem folder = await client.Drives[pathUri.DriveId].Items[pathUri.FolderId].GetAsync();

    DriveItem file = await client.Drives[pathUri.DriveId]
      .Items[pathUri.FolderId]
      .ItemWithPath(newFileName)
      .Content
      .PutAsync(content);

    return BuildFile(site, drive, file);    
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
      Name = "/",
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
  private Abstractions.Models.FileSystem.Folder BuildFolder(Microsoft.Graph.Models.Site site)
  {
    return new Abstractions.Models.FileSystem.Folder()
    {
      Provider = this.Key,
      Path = new PathUri(site.Id).FullPath,
      Name = site.DisplayName,
      Parent = BuildRootFolder(),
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
  private Abstractions.Models.FileSystem.Folder BuildFolder(Microsoft.Graph.Models.Site site, Microsoft.Graph.Models.Drive drive)
  {
    return new Abstractions.Models.FileSystem.Folder()
    {
      Provider = this.Key,
      Path = new PathUri(site.Id, drive.Id).FullPath,
      Name = drive.Name,
      DateModified = drive.LastModifiedDateTime.HasValue ? drive.LastModifiedDateTime.Value.DateTime : DateTime.MinValue,
      Parent = new() { Provider = this.Key, Path = new PathUri(site.Id).FullPath },

      Capabilities = FileSystemCapabilities.Drive,
      FolderValidationRules = FileSystemValidationRules.Folder,
      FileValidationRules = FileSystemValidationRules.File
    };
  }

  /// <summary>
  /// Build a folder object representing a SharePoint folder.
  /// </summary>
  /// <param name="folder"></param>
  /// <returns></returns>
  private Abstractions.Models.FileSystem.Folder BuildFolder(Site site, Drive drive, DriveItem folder)
  {
    return new Abstractions.Models.FileSystem.Folder()
    {
      Provider = this.Key,
      Path = new PathUri(site.Id, drive.Id, folder.Id).FullPath,
      Name = folder.Name,
      Parent = new() { Provider = this.Key, Path = new PathUri(site.Id, drive.Id, folder.Id).Parent.FullPath },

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
      Path = new PathUri(site.Id, file.ParentReference.DriveId, file.ParentReference.Id, file.Id).FullPath,

      Name = file.Name,
      Parent = new() { Provider = this.Key, Path = new PathUri(site.Id, drive.Id, file.ParentReference.Id).FullPath },
      Capabilities = FileSystemCapabilities.File
    };
  }
}
