using Azure.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;

namespace Nucleus.Extensions.SharePointFileSystemProvider;

public class FileSystemProvider : Abstractions.FileSystemProviders.FileSystemProvider
{
  private FileSystemProviderOptions Options { get; } = new();

  private static readonly string[] SCOPES = ["https://graph.microsoft.com/.default"];

  // Keep track of home directories that have been logged, so we don't log the same warning multiple times. We use 
  // the home directory as the key because it is easily available, rather than a site ID.
  private static List<string> WarningsLogged = [];

  private ILogger Logger { get; }

  /// <summary>
  /// These are sites that we want to exclude from the list of SharePoint sites available to the user. This list is from
  /// https://learn.microsoft.com/en-us/sharepoint/manage-sites-in-new-admin-center
  /// </summary>
  private static readonly List<string> SPECIAL_SITE_PREFIXES = 
  [
    "/sites/appCatalog",              // App catalog
    "/sites/ContentTypeHub",          // Content hub host
    "/sites/CompliancePolicyCenter",  // Policy center
    "/portal/hub",                    // PointPublishing hub
    "/search",                        // Search site
    "/personal/"                      // OneDrive sites
  ];

  private static readonly Dictionary<string, GraphServiceClient> ClientCache = [];

  /// <summary>
  /// Constructor. We set the capabilities of this file system provider to indicate that it does not support the site home directory.
  /// </summary>
  public FileSystemProvider(ILogger<FileSystemProvider> logger)
  {
    this.Capabilities = new() { SupportsSiteHomeDirectory = false };
    this.Logger = logger;
  }

  /// <summary>
  /// Return existing/create a new GraphServiceClient, using either a client secret or certificate for authentication.
  /// </summary>
  /// <returns></returns>
  /// <exception cref="InvalidOperationException"></exception>
  /// <remarks>
  /// GraphServiceClient instances are cached so that we don't have to re-authenticate for every request.
  /// </remarks>
  private GraphServiceClient GetClient()
  {
    // https://learn.microsoft.com/en-us/graph/sdks/create-client?tabs=csharp

    if (!ClientCache.TryGetValue(this.Key, out GraphServiceClient client))
    {
      if (string.IsNullOrEmpty(this.Options.TenantId))
      {
        throw new InvalidOperationException("TenantId has not been configured.");
      }

      if (string.IsNullOrEmpty(this.Options.ClientId))
      {
        throw new InvalidOperationException("ClientId has not been configured.");
      }

      if (!String.IsNullOrEmpty(this.Options.ClientSecret))
      {
        client = new GraphServiceClient(BuildClientSecretCredential(), SCOPES);
        ClientCache.Add(this.Key, client);
      }
      else if (!String.IsNullOrEmpty(this.Options.CertificateFile))
      {
        client = new GraphServiceClient(BuildCertificateCredentialFromFile(), SCOPES);
        ClientCache.Add(this.Key, client);
      }
      else if (!String.IsNullOrEmpty(this.Options.CertificateIdentity))
      {
        client = new GraphServiceClient(BuildCertificateCredentialFromStore(), SCOPES);
        ClientCache.Add(this.Key, client);
      }
      else
      {
        throw new InvalidOperationException("Neither client secret or certificate have been set.");
      }
    }

    return client;
  }

  /// <summary>
  /// Build a ClientSecretCredential, using the configured client secret.
  /// </summary>
  /// <returns></returns>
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

  /// <summary>
  /// Build a ClientCertificateCredential, using the certificate file from configuration.
  /// </summary>
  /// <returns></returns>
  private ClientCertificateCredential BuildCertificateCredentialFromFile()
  {

    X509Certificate2 clientCertificate = X509CertificateLoader.LoadPkcs12FromFile(this.Options.CertificateFile, this.Options.CertificatePassword);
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

  /// <summary>
  /// Build a ClientCertificateCredential, using the certificate file from configuration.
  /// </summary>
  /// <returns></returns>
  private ClientCertificateCredential BuildCertificateCredentialFromStore()
  {
    X509Certificate2 clientCertificate = FindCertificate(this.Options.CertificateIdentity, StoreName.My, StoreLocation.LocalMachine);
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

  /// <summary>
  /// Reads a certificate from the specified certificate store and location which matches the specified identity, which can be the certificate 
  /// thumbprint, serial number, subject key identifier or subject name.
  /// </summary>
  /// <param name="certificateIdentity"></param>
  /// <param name="allowInvalidCertificate"></param>
  /// <param name="storeName"></param>
  /// <param name="storeLocation"></param>
  /// <returns></returns>
  /// <exception cref="InvalidOperationException"></exception>
  private static X509Certificate2 FindCertificate(string certificateIdentity, StoreName storeName, StoreLocation storeLocation)
  {
    List<X509Certificate2> certificates = [];

    using (X509Store certificateStore = new(storeName, storeLocation))
    {
      certificateStore.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);

      // find the certificate
      foreach (X509FindType searchType in new[] { X509FindType.FindByThumbprint, X509FindType.FindBySerialNumber, X509FindType.FindBySubjectKeyIdentifier, X509FindType.FindBySubjectName })
      {
        X509Certificate2Collection foundCertificates = certificateStore.Certificates.Find(searchType, certificateIdentity, true);
        if (foundCertificates.Count > 0)
        {
          certificates.AddRange(foundCertificates.OfType<X509Certificate2>());
        }
      }

      certificateStore.Close();
    }

    if (certificates.Count == 1)
    {
      return certificates.First();
    }
    else if (certificates.Count == 0)
    {
      return null;
    }
    else
    {
      // return the matching certificate with the latest expiration date
      return certificates.OrderByDescending(certificate => certificate.NotAfter).First();
    }
  }

  public override void Configure(IConfigurationSection configSection, string homeDirectory)
  {
    if (!String.IsNullOrEmpty(homeDirectory))
    {
      if (!WarningsLogged.Contains(homeDirectory))
      {
        WarningsLogged.Add(homeDirectory);
        this.Logger.LogWarning("The SharePoint File System Provider does not support Site Home Directory. The configured home directory '{homedir}' for this site will be ignored.", homeDirectory);
      }
    }
    configSection.Bind(this.Options);
  }

  /// <summary>
  /// Create a new folder.
  /// </summary>
  /// <param name="parentPath"></param>
  /// <param name="newFolder"></param>
  /// <returns></returns>
  /// <exception cref="InvalidOperationException"></exception>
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
        .Items[pathUri.FolderId]
        .Children
        .PostAsync(folder);

      PathUri parent = new(pathUri.SiteId, pathUri.DriveId, pathUri.FolderId);

      return BuildFolder(site, drive, parent, newDriveItem);
    }
    else
    {
      throw new InvalidOperationException($"Path is not a folder or drive: '{parentPath}'");
    }
  }

  /// <summary>
  /// Delete a folder.
  /// </summary>
  /// <param name="path"></param>
  /// <param name="recursive"></param>
  /// <returns></returns>
  /// <exception cref="InvalidOperationException"></exception>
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
        .Items[pathUri.FolderId]
        .DeleteAsync();
    }
  }

  /// <summary>
  /// Rename a folder.
  /// </summary>
  /// <param name="path"></param>
  /// <param name="newName"></param>
  /// <returns></returns>
  /// <exception cref="InvalidOperationException"></exception>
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
      PathUri parent = new(pathUri.SiteId, pathUri.DriveId, pathUri.FolderId);

      DriveItem patch = new() { Name = newName };

      DriveItem folder = await client.Drives[pathUri.DriveId]
        .Items[pathUri.FolderId]
         .PatchAsync(patch);

      return BuildFolder(site, drive, parent, folder);
    }
  }

  public override async Task<Abstractions.Models.FileSystem.Folder> ListFolder(string path)
  {
    return await ListFolder(path, "");
  }

  /// <summary>
  /// Return a Folder object which includes the contents of the folder specified folder (Files and SubFolders).
  /// </summary>
  /// <param name="path"></param>
  /// <param name="pattern"></param>
  /// <returns></returns>
  /// <remarks>
  /// For every call at the "folder" level, we need to call the Graph API to get the:
  /// - Site, because the Id returned in the Site object is different than the site Id returned in the DriveItem.ParentReference.SiteId property.
  /// - Drive, because we need the drive name and last modified date when we are at the drive level.
  /// This may seem inefficient, but we cache Nucleus folder objects, so we don't need to call this method often.
  /// </remarks>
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
          options.QueryParameters.Select =
          [
            nameof(Site.Id),
            nameof(Site.Name),
            nameof(Site.DisplayName),
            nameof(Site.WebUrl),
            nameof(Site.LastModifiedDateTime)
          ];
        });

        foreach (Site site in sites.Value.Where(site => !String.IsNullOrEmpty(site.DisplayName) && IsActive(site)))
        {
          folder.Folders.Add(BuildFolder(site));
        }

        break;
      }
      case PathUri.PathUriTypes.Site:
      {
        // list drives
        Site site = await client.Sites[pathUri.SiteId]
          .GetAsync();

        DriveCollectionResponse drives = await client.Sites[pathUri.SiteId]
          .Drives
          .GetAsync();

        foreach (Drive drive in drives.Value)
        {
          folder.Folders.Add(BuildFolder(site, drive));
        }

        break;
      }
      case PathUri.PathUriTypes.Drive:
      {
        // list top level files and folders
        Site site = await client.Sites[pathUri.SiteId]
          .GetAsync();

        Drive drive = await client.Drives[pathUri.DriveId]
          .GetAsync();

        PathUri parent = new(pathUri.SiteId, pathUri.DriveId);

        DriveItemCollectionResponse items = await ListFolder(client, pathUri);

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
              if (String.IsNullOrEmpty(pattern) || System.Text.RegularExpressions.Regex.IsMatch(item.Name, pattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase))
              {
                folder.Files.Add(BuildFile(site, drive, item));
              }
            }

            return true; // Return true to continue iterating, false to stop
          });

        await pageIterator.IterateAsync();

        break;
      }

      case PathUri.PathUriTypes.Folder:
      {
        // folder - list files and subfolders
        Site site = await client.Sites[pathUri.SiteId]
          .GetAsync();

        Drive drive = await client.Drives[pathUri.DriveId]
          .GetAsync();

        PathUri parent = new(pathUri.SiteId, pathUri.DriveId, pathUri.FolderId);

        DriveItemCollectionResponse items = await ListFolder(client, pathUri);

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
              if (String.IsNullOrEmpty(pattern) || System.Text.RegularExpressions.Regex.IsMatch(item.Name, pattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase))
              {
                folder.Files.Add(BuildFile(site, drive, item));
              }
            }

            return true; //continue iterating
          });

        await pageIterator.IterateAsync();

        break;
      }
    }

    return folder;
  }

  /// <summary>
  /// Helper method to call the Graph API to list the contents of a folder or drive.
  /// </summary>
  /// <param name="client"></param>
  /// <param name="pathUri"></param>
  /// <returns></returns>
  /// <exception cref="InvalidOperationException"></exception>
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
        return await client.Drives[pathUri.DriveId]
          .Items[pathUri.FolderId]
          .Children
          .GetAsync();
    }

    throw new InvalidOperationException($"Path is not a folder or drive: '{pathUri.FullPath}'");
  }

  /// <summary>
  /// Determine if a site is "active" and should be shown to the user. SharePoint auto-generates all kinds of weird sites, this is 
  /// to exclude those from the list of sites presented to the user.
  /// The "rules" for "Active" sites come from https://learn.microsoft.com/en-us/sharepoint/manage-sites-in-new-admin-center
  /// </summary>
  /// <param name="site"></param>
  /// <returns></returns>
  private static Boolean IsActive(Site site)
  {
    if (String.IsNullOrEmpty(site.WebUrl)) return false;

    if (Uri.TryCreate(site.WebUrl, new UriCreationOptions(), out Uri webUri))
    {
      // return false to filter out sites that are not active.
      if (SPECIAL_SITE_PREFIXES.Any(specialUrl => webUri.LocalPath.StartsWith(specialUrl, StringComparison.OrdinalIgnoreCase)))
      {
        return false;
      }
      return true;
    }

    return false;
  }

  /// <summary>
  /// Get a folder by path, without the child objects (folders and files).
  /// </summary>
  /// <param name="path"></param>
  /// <returns></returns>
  /// <remarks>
  /// For every call, we need to call the Graph API to get the:
  /// - Site, because the Id returned in the Site object is different than the site Id returned in the DriveItem.ParentReference.SiteId property.
  /// - Drive, because we need the drive name and last modified date when we are at the drive level.
  /// This may seem inefficient, but we cache Nucleus folder objects, so we don't need to call this method often.
  /// </remarks>
  public override async Task<Abstractions.Models.FileSystem.Folder> GetFolder(string path)
  {
    PathUri pathUri = new(path, true);
    GraphServiceClient client = GetClient();

      switch (pathUri.PathUriType)
      {
        case PathUri.PathUriTypes.Root:
          return BuildRootFolder();

        case PathUri.PathUriTypes.Site:
        {
          Site site = await client.Sites[pathUri.SiteId]
                        .GetAsync();

          return BuildFolder(site);
        }
        case PathUri.PathUriTypes.Drive:
        {
          Site site = await client.Sites[pathUri.SiteId]
                        .GetAsync();
          Drive drive = await client.Drives[pathUri.DriveId]
                        .GetAsync();

          return BuildFolder(site, drive);
        }
        case PathUri.PathUriTypes.Folder:
        {
          Site site = await client.Sites[pathUri.SiteId].GetAsync();
          Drive drive = await client.Drives[pathUri.DriveId].GetAsync();

          DriveItem folder = await client.Drives[pathUri.DriveId]
            .Items[pathUri.FolderId]
            .GetAsync();

          PathUri parent = ParentIsDriveRoot(drive, folder) 
            ? new(pathUri.SiteId, pathUri.DriveId) 
            : new(pathUri.SiteId, pathUri.DriveId, folder.ParentReference.Id);
          
          return BuildFolder(site, drive, parent, folder);
        }
        default:
          throw new InvalidOperationException($"Invalid PathUriType {pathUri.PathUriType}.");
      }
    
  }

  /// <summary>
  /// Get a file's meta-data by path.
  /// </summary>
  /// <param name="path"></param>
  /// <returns></returns>
  /// <exception cref="InvalidOperationException"></exception>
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
      Site site = await client.Sites[pathUri.SiteId]
        .GetAsync();

      Drive drive = await client.Drives[pathUri.DriveId]
        .GetAsync();

      DriveItem file = await client.Drives[pathUri.DriveId]
        .Items[pathUri.FileId]
        .GetAsync();

      return BuildFile(site, drive, file);
    }
  }

  /// <summary>
  /// Get a direct URL to a file.
  /// </summary>
  /// <param name="path"></param>
  /// <param name="expiresOn"></param>
  /// <returns></returns>
  /// <exception cref="InvalidOperationException"></exception>
  /// <remarks>
  /// We have an implementation here, but it will not be called because we set CanDirectLink = false
  /// in all cases.
  ///
  /// The Graph API/Sharepoint can return an attribute called @microsoft.graph.downloadUrl, but 
  /// this does not behave the same way as SAS URLs in Azure Blob Storage.  It is a short-lived URL
  /// that expires after a few minutes, so it is not useful for our purposes. Also it returns 
  /// content-disposition:attachment which forces a download rather than allowing the browser to
  /// display the file inline.
  /// When we specify CanDirectLink = false (refer to the FileSystemCapabilities class), the Nucleus file 
  /// system provider will generate a URL to the FileController Index action which will act as an 
  /// intermediary to stream the file from SharePoint to the browser - we ignore the content-disposition header.
  /// </remarks>
  public override async Task<Uri> GetFileDirectUrl(string path, DateTime expiresOn)
  {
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

  /// <summary>
  /// Retrieve a file's contents as a stream.
  /// </summary>
  /// <param name="path"></param>
  /// <returns></returns>
  /// <exception cref="InvalidOperationException"></exception>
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

  /// <summary>
  /// Delete a file.
  /// </summary>
  /// <param name="path"></param>
  /// <returns></returns>
  /// <exception cref="InvalidOperationException"></exception>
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

  /// <summary>
  /// Rename a file.
  /// </summary>
  /// <param name="path"></param>
  /// <param name="newName"></param>
  /// <returns></returns>
  /// <exception cref="InvalidOperationException"></exception>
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
      Site site = await client.Sites[pathUri.SiteId]
        .GetAsync();

      Drive drive = await client.Drives[pathUri.DriveId]
        .GetAsync();

      DriveItem patch = new() { Name = newName };

      DriveItem file = await client.Drives[pathUri.DriveId]
         .Items[pathUri.FileId]
         .PatchAsync(patch);

      return BuildFile(site, drive, file);
    }
  }

  /// <summary>
  /// Save a new file to the specified folder.
  /// </summary>
  /// <param name="parentPath"></param>
  /// <param name="newFileName"></param>
  /// <param name="content"></param>
  /// <param name="overwrite"></param>
  /// <returns></returns>
  /// <exception cref="InvalidOperationException"></exception>
  public override async Task<Abstractions.Models.FileSystem.File> SaveFile(string parentPath, string newFileName, Stream content, bool overwrite)
  {
    PathUri pathUri = new(parentPath, true);
    GraphServiceClient client = GetClient();

    Site site = await client.Sites[pathUri.SiteId]
      .GetAsync();

    Drive drive = await client.Drives[pathUri.DriveId]
      .GetAsync();

    if (pathUri.PathUriType == PathUri.PathUriTypes.Drive)
    {
      // at the drive level, we have to call .Root
      DriveItem file = await client.Drives[pathUri.DriveId]
        .Root
        .ItemWithPath(newFileName)
        .Content
        .PutAsync(content);

      return BuildFile(site, drive, file);
    }
    else if (pathUri.PathUriType == PathUri.PathUriTypes.Folder)
    {
      // at the folder level, we have to call .Items[folder-id]
      DriveItem file = await client.Drives[pathUri.DriveId]
        .Items[pathUri.FolderId]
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
  /// Build a folder object representing the top level 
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
  /// Build a folder object representing a SharePoint Site.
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
  /// Build a folder object representing a folder, which exists inside a SharePoint site and drive.
  /// </summary>
  /// <param name="site"></param>
  /// <param name="drive"></param>
  /// <param name="folder"></param>
  /// <returns></returns>
  private Abstractions.Models.FileSystem.Folder BuildFolder(Site site, Drive drive, PathUri parent, DriveItem folder)
  {
    return new Abstractions.Models.FileSystem.Folder()
    {
      Provider = this.Key,
      Path = new PathUri(site.Id, drive.Id, folder.Id).FullPath,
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
    PathUri parent = ParentIsDriveRoot(drive, file) 
      ? new(site.Id, drive.Id)
      : new(site.Id, drive.Id, file.ParentReference.Id);

    return new Abstractions.Models.FileSystem.File()
    {
      Provider = this.Key,
      Path = new PathUri(site.Id, file.ParentReference.DriveId, file.ParentReference.Id, file.Id).FullPath,
      DateModified = file.LastModifiedDateTime.HasValue ? file.LastModifiedDateTime.Value.DateTime : DateTime.UtcNow,
      Name = file.Name,
      Size = file.Size.HasValue ? file.Size.Value : 0,
      Parent = new() { Provider = this.Key, Path = parent.FullPath },
      Capabilities = FileSystemCapabilities.File
    };
  }

  /// <summary>
  /// Return whether the parent of the specified folder or file is the root of the drive.
  /// </summary>
  /// <param name="drive"></param>
  /// <param name="folderOrFile"></param>
  /// <returns></returns>
  /// <remarks>
  /// In SharePoint, a Site contains one or more Drives (document libraries), and each Drive has one root folder, which can contain
  /// Files and Folders. We don't represent the Drive's root folder in our file system - the Drive and the Drive's root folder are the same
  /// thing to us, so when we are building a Folder or File object (or specifying their parent), we need to determine if the parent of the 
  /// Folder or File is the Drive's root folder so that we can build a return Folder object which represents the Drive rather than the Drive's 
  /// "root" folder.
  /// </remarks>
  private static Boolean ParentIsDriveRoot(Drive drive, DriveItem folderOrFile)
  {
    string path = $"{folderOrFile.ParentReference.Path}";
    string rootPath = $"/drives/{drive.Id}/root:";

    return (path.Equals(rootPath));
  }
}
