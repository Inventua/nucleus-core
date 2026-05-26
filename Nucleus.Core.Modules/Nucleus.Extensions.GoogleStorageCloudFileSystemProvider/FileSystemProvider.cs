using Google.Api.Gax;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Storage.V1;
using Microsoft.Extensions.Configuration;
using Nucleus.Abstractions.Models.FileSystem;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Nucleus.Extensions.GoogleStorageCloudFileSystemProvider;

/// <summary>
/// Amazon S3 file system provider.
/// </summary>

public class FileSystemProvider : Abstractions.FileSystemProviders.FileSystemProvider
{
  private FileSystemProviderOptions Options { get; } = new();
  private string RootPath { get; set; }


  /// <summary>
  /// Enum used to specify items to include in the result of a call to ListItems.
  /// </summary>
  [Flags]
  public enum ListItemsOptions
  {
    /// <summary>
    /// Include folders and containers 
    /// </summary>
    Folders = 1,
    /// <summary>
    /// Include files 
    /// </summary>
    Files = 2,
    /// <summary>
    /// Include folders and containers and files.
    /// </summary>
    All = -1
  }

  public FileSystemProvider()
  {
    this.Capabilities = new()
    {
      DirectUrlExpiry = TimeSpan.FromDays(7)
    };
  }

  public override void Configure(IConfigurationSection configSection, string HomeDirectory)
  {
    configSection.Bind(this.Options);
    if (!String.IsNullOrEmpty(this.Options.RootPath))
    {
      this.RootPath = this.Options.RootPath;
    }
    else
    {
      this.RootPath = "";
    }
  }

  /// <inheritdoc />
  public override string GetRootUri()
  {
    PathUri path = new(this.RootPath, "");

    return this.Options.ServiceUrl + "/" + path.BucketName + "/";
  }

  /// <summary>
  /// Configure and return an instance of the GoogleStorageCloudClient class.
  /// </summary>
  /// <returns>
  /// An instance of the GoogleStorageCloudClient class which can be used to call S3 API functions.
  /// </returns>
  private StorageClient BuildClient()
  {
    StorageClientBuilder builder = new()
    {
      GoogleCredential = CredentialFactory.FromFile<ServiceAccountCredential>(this.Options.CredentialsFile).ToGoogleCredential()
      //GoogleCredential = GoogleCredential.FromFile(this.Options.CredentialsFile)
    };
    StorageClient result = builder.Build();

    return result;
  }

  public override async Task<Folder> CreateFolder(string parentPath, string newFolder)
  {
    PathUri path = new(this.RootPath, parentPath, newFolder, true);

    using (StorageClient client = BuildClient())
    {
      if (path.Parent.PathUriType == PathUri.PathUriTypes.Root)
      {
        throw new NotSupportedException();
      }      
      else
      {
        // create a folder
        Google.Apis.Storage.v1.Data.Object folder = new() { Bucket = path.BucketName, Name = path.Key };
        using System.IO.MemoryStream data = new();
        var uploader = client.CreateObjectUploader(folder, data, new UploadObjectOptions()
        {
          
        });

        await uploader.UploadAsync();
      }
    }

    return BuildFolder(path);
  }

  public override async Task DeleteFile(string path)
  {
    using (var client = BuildClient())
    {
      PathUri pathUri = new(this.RootPath, path);
      Google.Apis.Storage.v1.Data.Object file = new() { Bucket = pathUri.BucketName, Name = pathUri.Key };

      await client.DeleteObjectAsync(file);
    }
  }

  public override async Task DeleteFolder(string path, bool recursive)
  {
    using (var client = BuildClient())
    {
      PathUri pathUri = new(this.RootPath, path, true);

      if (pathUri.PathUriType == PathUri.PathUriTypes.Bucket)
      {
        throw new NotSupportedException();
      }
      else if (pathUri.PathUriType == PathUri.PathUriTypes.Folder)
      {
        // delete a folder
        if (!recursive)
        {
          // check that the folder doesn't contain any items - as folders are just a zero length AWS item, deleting one would not
          // check if there are files "in" the folder(because there is no such thing) 
          if ((await ListItems(pathUri, ListItemsOptions.All, 1)).Count != 0)
          {
            throw new InvalidOperationException($"Folder {path} was not deleted because it is not empty.");
          }
        }
        else
        {
          // recursive: we must delete "child items" ourselves, as Google Cloud storage does not have a recursive option
          foreach (Abstractions.Models.FileSystem.FileSystemItem child in await ListItems(pathUri, ListItemsOptions.All))
          {
            if (child is Abstractions.Models.FileSystem.Folder)
            {
              await DeleteFolder(child.Path, recursive);
            }
            else if (child is Abstractions.Models.FileSystem.File)
            {
              await DeleteFile(child.Path);
            }
          }
        }

        // delete the "folder"
        Google.Apis.Storage.v1.Data.Object folder = new() { Bucket = pathUri.BucketName, Name = pathUri.Key };
        await client.DeleteObjectAsync(folder);
      }
    }
  }

  public override async Task<Abstractions.Models.FileSystem.File> GetFile(string path)
  {
    PathUri pathUri = new(this.RootPath, path);

    using (StorageClient client = BuildClient())
    {
      if (pathUri.PathUriType != PathUri.PathUriTypes.File)
      {
        throw new InvalidOperationException("Specified path is not a file.");
      }

      return BuildFile(await client.GetObjectAsync(pathUri.BucketName, pathUri.Key));
    }
  }

  public override async Task<System.Uri> GetFileDirectUrl(string path, DateTime expiresOn)
  {
    // set cache expiry to 30 minutes less than requested so a browser doesn't ever try a direct url that won't work
    TimeSpan expiration = expiresOn.Subtract(TimeSpan.FromMinutes(30)) - DateTime.UtcNow;

    PathUri pathUri = new(this.RootPath, path);

    if (pathUri.PathUriType != PathUri.PathUriTypes.File)
    {
      throw new InvalidOperationException("Specified path is not a file.");
    }

    using (StorageClient client = BuildClient())
    {
      ServiceAccountCredential credential = await CredentialFactory.FromFileAsync<ServiceAccountCredential>(this.Options.CredentialsFile, System.Threading.CancellationToken.None);
      UrlSigner urlSigner = UrlSigner.FromCredential(credential.ToGoogleCredential());
      //UrlSigner urlSigner = await UrlSigner.FromCredentialFileAsync(this.Options.CredentialsFile);

      Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider extensionProvider = new();

      if (!extensionProvider.TryGetContentType(pathUri.FileName, out string mimeType))
      {
        mimeType = "application/octet-stream";
      }
      if (mimeType.StartsWith("text/") && !mimeType.Contains("utf-8", StringComparison.OrdinalIgnoreCase))
      {
        mimeType += "; charset=utf-8";
      }
      string signedUrl = await urlSigner.SignAsync
      (
        UrlSigner.RequestTemplate
        .FromBucket(pathUri.BucketName)
        .WithObjectName(pathUri.Key)
        .WithHttpMethod(System.Net.Http.HttpMethod.Get)
        .WithQueryParameters(new Dictionary<string, IEnumerable<string>>
        {
          { "response-content-type", [ mimeType ] },
          { "response-content-disposition", [ $"filename=\"{pathUri.FileName}\"" ] }
        }),
        UrlSigner.Options.FromDuration(expiration).WithSigningVersion(SigningVersion.V4)
      );

      if (!String.IsNullOrEmpty(signedUrl))
      {
        return new(signedUrl);
      }
      return null;
    }
  }

  public override async Task<System.IO.Stream> GetFileContents(string path)
  {
    PathUri pathUri = new(this.RootPath, path);
    System.IO.MemoryStream data = new();

    if (pathUri.PathUriType != PathUri.PathUriTypes.File)
    {
      throw new InvalidOperationException("Specified path is not a file.");
    }

    using (StorageClient client = BuildClient())
    {
      Google.Apis.Storage.v1.Data.Object file = new() { Bucket = pathUri.BucketName, Name = pathUri.Key };
      await client.DownloadObjectAsync(file, data);
      data.Position = 0;
      return data;
    }
  }

  public override async Task<Folder> GetFolder(string path)
  {
    PathUri pathUri = new(this.RootPath, path, true);

    using (var client = BuildClient())
    {
      switch (pathUri.PathUriType)
      {
        case PathUri.PathUriTypes.Root:
          // if we are at the top level, count the number of buckets.  If there is only one, automatically navigate to it

          List<FileSystemItem> buckets = await ListItems(new PathUri(this.RootPath, "", true), ListItemsOptions.Folders);
          if (buckets.Count == 1)
          {
            return buckets.First() as Folder;
          }
          return BuildFolder(new PathUri(this.RootPath, "", true));

        case PathUri.PathUriTypes.Bucket:
          return BuildFolder(pathUri);

        case PathUri.PathUriTypes.Folder:

          Google.Apis.Storage.v1.Data.Object folder = client.GetObject(pathUri.BucketName, pathUri.Key, new GetObjectOptions() { });
          return BuildFolder(folder);

        default:
          throw new InvalidOperationException("Specified path is not a folder.");
      }
    }
  }

  public override async Task<Folder> ListFolder(string path)
  {
    return await ListFolder(path, "");
  }

  public override async Task<Folder> ListFolder(string path, string pattern)
  {
    PathUri pathUri = new(this.RootPath, path, true);

    Folder folder = BuildFolder(pathUri);
    foreach (Abstractions.Models.FileSystem.FileSystemItem item in await ListItems(pathUri, ListItemsOptions.All))
    {
      if (item is Abstractions.Models.FileSystem.Folder)
      {
        folder.Folders.Add(item as Folder);
      }
      else if (item is File)
      {
        if (String.IsNullOrEmpty(pattern) || System.Text.RegularExpressions.Regex.IsMatch(item.Name, pattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase))
        {
          folder.Files.Add(item as File);
        }
      }
    }

    return folder;
  }

  public override async Task<Abstractions.Models.FileSystem.File> RenameFile(string path, string newName)
  {
    PathUri originalPathUri = new(this.RootPath, path);
    PathUri newPathUri = new(this.RootPath, originalPathUri.Parent.FullPath, newName, false);

    using (StorageClient client = BuildClient())
    {
      // 1. Copy the object to the new name
      await client.CopyObjectAsync
      (
        sourceBucket: originalPathUri.BucketName,
        sourceObjectName: originalPathUri.Key,
        destinationBucket: newPathUri.BucketName,
        destinationObjectName: newPathUri.Key
      );

      // 2. Delete the original object
      await client.DeleteObjectAsync
      (
        bucket: originalPathUri.BucketName,
        objectName: originalPathUri.Key
      );
    }

    return BuildFile(newPathUri);    
  }

  public override Task<Folder> RenameFolder(string path, string newName)
  {
    // Google Cloud Storage does not support folder renames, and the Build[Folder/File]Capabilities functions all signal that
    // renames are not supported, so this function should never be called.
    throw new NotImplementedException();
  }

  public override async Task<File> SaveFile(string parentPath, string newFileName, System.IO.Stream content, bool overwrite)
  {
    PathUri pathUri = new(this.RootPath, parentPath, newFileName, false);

    if (pathUri.PathUriType == PathUri.PathUriTypes.Root)
    {
      throw new InvalidOperationException("Cannot upload file to the root folder.");
    }

    using (StorageClient client = BuildClient())
    {
      Google.Apis.Storage.v1.Data.Object folder = new() { Bucket = pathUri.BucketName, Name = pathUri.Key };

      Google.Apis.Storage.v1.ObjectsResource.InsertMediaUpload uploader = client.CreateObjectUploader
      (
        folder, 
        content, 
        new UploadObjectOptions()
        {
          
        }
      );

      await uploader.UploadAsync();
    }

    return BuildFile(pathUri);
  }

  /// <summary>
  /// Return a list of items in the specified path.
  /// </summary>
  /// <param name="Path">Path to read items within</param>
  /// <param name="Options">Specifies whether to include folders, files or both</param>
  /// <returns>
  /// A list of items in the specified path.
  /// </returns>
  private async Task<List<Abstractions.Models.FileSystem.FileSystemItem>> ListItems(PathUri Path, ListItemsOptions Options)
  {
    return await ListItems(Path, Options, -1);
  }

  /// <summary>
  /// Return a list of items within the specified path.
  /// </summary>
  /// <param name="path">Path to read items within</param>
  /// <param name="Options">Specifies whether to include folders, files or both</param>
  /// <param name="Limit">Specifies the maximum number of items to return</param>
  /// <returns>
  /// A list of items in the specified path.
  /// </returns>
  public Task<List<Abstractions.Models.FileSystem.FileSystemItem>> ListItems(PathUri path, ListItemsOptions options, int limit)
  {
    List<FileSystemItem> results = [];

    using (StorageClient client = BuildClient())
    {
      switch (path.PathUriType)
      {
        case PathUri.PathUriTypes.Root:
        {
          // list buckets
          PagedAsyncEnumerable<Google.Apis.Storage.v1.Data.Buckets, Google.Apis.Storage.v1.Data.Bucket> buckets = client.ListBucketsAsync
          (
            this.Options.ProjectId, 
            new ListBucketsOptions() 
            { 
               
            }
          );

          // ignore Options (ListItemsOptions) for the top level, as there can only ever be buckets at this level	
          // We can't use Limit in the API call, because there's no such parameter
          foreach (Google.Apis.Storage.v1.Data.Bucket item in buckets.ToBlockingEnumerable())
          {
            results.Add(BuildFolder(new PathUri(this.RootPath, PathUri.RemoveRootPath(this.RootPath, path.BucketName), "", true)));
            if (results.Count == limit)
            {
              break;
            }
          }
          break;
        }

        case PathUri.PathUriTypes.Bucket:
        case PathUri.PathUriTypes.Folder:
        {
          // list "folders" and files in the bucket
          Google.Api.Gax.PagedAsyncEnumerable<Google.Apis.Storage.v1.Data.Objects, Google.Apis.Storage.v1.Data.Object> items =
            client.ListObjectsAsync
            (
              path.BucketName,
              path.Key,
              new ListObjectsOptions()
              {
                IncludeFoldersAsPrefixes = true,
                Delimiter = "/",
                IncludeTrailingDelimiter = true
              }
            );

          foreach (Google.Apis.Storage.v1.Data.Object item in items.ToBlockingEnumerable())
          {
            if (item.Name.EndsWith('/'))
            {
              // folder
              if (options.HasFlag(ListItemsOptions.Folders))
              {
                // as with Amazon S3, "folders" are represented by a placeholder entry, which we do not want to include
                // or display.
                if (item.Name != path.Key)
                {
                  results.Add(BuildFolder(item));
                }
              }
            }
            else
            {
              // file
              if (options.HasFlag(ListItemsOptions.Files))
              {
                results.Add(BuildFile(item));
              }
            }

          }
          break;
        }

      }
    }

    return Task.FromResult(results);
  }

  private Abstractions.Models.FileSystem.File BuildFile(Google.Apis.Storage.v1.Data.Object fileInfo)
  {
    PathUri newItem = new(this.RootPath, PathUri.RemoveRootPath(this.RootPath, fileInfo.Bucket), fileInfo.Name, false);
    File file = BuildFile(newItem);
    file.Size = (long)fileInfo.Size;
    file.DateModified = fileInfo.UpdatedDateTimeOffset.HasValue ? fileInfo.UpdatedDateTimeOffset.Value.DateTime.ToUniversalTime() : DateTime.MinValue;

    return file;
  }

  private Abstractions.Models.FileSystem.File BuildFile(PathUri pathUri)
  {
    return new Abstractions.Models.FileSystem.File()
    {
      Provider = this.Key,
      Path = pathUri.RelativePath,
      Name = pathUri.DisplayName,
      Parent = new Folder { Provider = this.Key, Path = pathUri.Parent.RelativePath },
      Capabilities = FileSystemCapabilities.File
    };
  }

  private Folder BuildFolder(PathUri path)
  {
    if (path.PathUriType == PathUri.PathUriTypes.Root)
    {
      // root level
      return new Folder()
      {
        Provider = this.Key,
        Path = "",
        Name = "/",
        Parent = null,
        Capabilities = FileSystemCapabilities.Root,
        FolderValidationRules = FileSystemValidationRules.Root
      };
    }
    else if (path.PathUriType == PathUri.PathUriTypes.Bucket && path.BucketName.Equals(this.RootPath, StringComparison.OrdinalIgnoreCase))
    {
      // root path is a bucket
      return new Folder()
      {
        Provider = this.Key,
        Path = "",
        Name = "/",
        Parent = null,
        Capabilities = FileSystemCapabilities.Bucket,
        FolderValidationRules = FileSystemValidationRules.Bucket
      };
    }
    else if (path.PathUriType == PathUri.PathUriTypes.Bucket)
    {
      // top level
      return new Folder()
      {
        Provider = this.Key,
        Path = path.BucketName,
        Name = path.BucketName,
        Parent = new Folder { Provider = this.Key, Path = path.Parent.RelativePath },
        Capabilities = FileSystemCapabilities.Bucket,
        FolderValidationRules = FileSystemValidationRules.Bucket
      };
    }
    else if (path.PathUriType == PathUri.PathUriTypes.Folder && path.FullPath.Equals(PathUri.AddDelimiter(this.RootPath), StringComparison.OrdinalIgnoreCase))
    {
      // root path is a folder
      return new Folder()
      {
        Provider = this.Key,
        Path = "",
        Name = "/",
        Parent = null,
        Capabilities = FileSystemCapabilities.Folder,
        FolderValidationRules = FileSystemValidationRules.Folder,
        FileValidationRules = FileSystemValidationRules.Folder
      };
    }
    else
    {
      return new Folder()
      {
        Provider = this.Key,
        Path = path.RelativePath,
        Name = path.DisplayName,
        Parent = new Folder { Provider = this.Key, Path = path.Parent.RelativePath },
        Capabilities = FileSystemCapabilities.Folder,
        FolderValidationRules = FileSystemValidationRules.Folder,
        FileValidationRules = FileSystemValidationRules.Folder
      };
    }
  }

  private Folder BuildFolder(Google.Apis.Storage.v1.Data.Object folder)
  {
    PathUri path = new(this.RootPath, folder.Bucket, folder.Name, true);
    Folder result = BuildFolder(path);
    result.DateModified = folder.UpdatedDateTimeOffset.HasValue ? folder.UpdatedDateTimeOffset.Value.DateTime.ToUniversalTime() : DateTime.MinValue;
    
    return result;

    ////return new Folder()
    ////{
    ////  Provider = this.Key,
    ////  Path = path.RelativePath,
    ////  Name = path.DisplayName,
    ////  DateModified = folder.UpdatedDateTimeOffset.HasValue ? folder.UpdatedDateTimeOffset.Value.DateTime.ToUniversalTime() : DateTime.MinValue,
    ////  Parent = new Folder { Provider = this.Key, Path = path.Parent.RelativePath },
    ////  Capabilities = FileSystemCapabilities.Folder,
    ////  FolderValidationRules = FileSystemValidationRules.Folder,
    ////  FileValidationRules = FileSystemValidationRules.File
    ////};
  }
}