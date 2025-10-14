using System;
using System.ComponentModel;

namespace Nucleus.Extensions.SharePointFileSystemProvider;

/// <summary>
/// Represents a Azure Storage object path and provides parsing and access to parts of the path.
/// </summary>
[DefaultBindingProperty("Path")]
public class PathUri
{
  /// <summary>
  /// Path part delimiter
  /// </summary>
  public const char PATH_DELIMITER = '|';

  //public const string TOP_LEVEL_PATH = "/";

  private static readonly char[] DirectorySeparators = [System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar];

  /// <summary>
  /// Path type
  /// </summary>
  public enum PathUriTypes
  {
    /// <summary>
    /// The path is the root, which contains sites.
    /// </summary>
    Root,
    /// <summary>
    /// The path is a Site, which contains drives.
    /// </summary>
    Site,
    /// <summary>
    /// The path is a Drive.
    /// </summary>
    Drive,
    /// <summary>
    /// The path is a folder.
    /// </summary>
    Folder,
    /// <summary>
    /// The path is a file.
    /// </summary>
    File
  }

  /// <value>
  /// Site Id component of the path.
  /// </value>
  public string SiteId { get; private set; }

  /// <value>
  /// Drive Id component of the path.
  /// </value>
  public string DriveId { get; private set; }

  /// <value>
  /// Folder path.
  /// </value>
  public string FolderId { get; private set; }

  /// <value>
  /// File Id component of the path.
  /// </value>
  public string FileId { get; private set; }

  ///// <value>
  ///// Key component of the path.
  ///// </value>
  //public string Key { get; private set; }

  /// <summary>
  /// Create a PathUri reprenting the root.
  /// </summary>
  public PathUri()
  {

  }

  /// <summary>
  /// Create a PathUri for a site.
  /// </summary>
  /// <param name="SiteId">Sharepoint Site Id</param>
  public PathUri(string siteId)
  {
    this.SiteId = siteId;
  }

  /// <summary>
  /// Creae a PathUri for a drive.
  /// </summary>
  /// <param name="SiteId">Sharepoint Site Id</param>
  /// <param name="DriveId">SharePoint drive Id</param>
  public PathUri(string siteId, string driveId)
  {
    this.SiteId = siteId;
    this.DriveId = driveId;
  }

  /// <summary>
  /// Create a PathUri for a folder.
  /// </summary>
  /// <param name="SiteId">Sharepoint Site Id</param>
  /// <param name="DriveId">SharePoint drive Id</param>
  /// <param name="folderId">Sharepoint folder Id</param>
  public PathUri(string siteId, string driveId, string folderId)
  {
    this.SiteId = siteId;
    this.DriveId = driveId;
    this.FolderId = folderId;
  }

  /// <summary>
  /// Create a PathUri for a file.
  /// </summary>
  /// <param name="siteId">Sharepoint Site Id</param>
  /// <param name="driveId">SharePoint drive Id</param>
  /// <param name="folderId">Folder Id</param>
  /// <param name="fileId">File ID</param>
  public PathUri(string siteId, string driveId, string folderId, string fileId)
  {
    this.SiteId = siteId;
    this.DriveId = driveId;
    this.FolderId = folderId;
    this.FileId = fileId;
  }

  /// <summary>
  /// Constructor
  /// </summary>
  /// <param name="Path">String representation of the path</param>
  /// <param name="isFolder"></param>
  public PathUri(string path, Boolean isFolder)
  {
    // TODO: Review this
    Parse(isFolder && !String.IsNullOrEmpty(path) ? path : path ?? "");
  }

  private void Parse(string path)
  {
    string fullPath = path;

    string[] pathParts = fullPath.Split(PATH_DELIMITER, StringSplitOptions.RemoveEmptyEntries);
    if (pathParts.Length == 0)
    {
      this.SiteId = "";
      this.DriveId = "";
      this.FolderId = "";
      this.FileId = "";
    }
    else
    {
      if (pathParts.Length > 0)
      {
        this.SiteId = pathParts[0];
      }

      if (pathParts.Length > 1)
      {
        this.DriveId = pathParts[1];
      }

      if (pathParts.Length > 2)
      {
        this.FolderId = pathParts[2];
      }

      if (pathParts.Length > 3)
      {
        this.FileId = pathParts[3];
      }
    }
  }

  /// <summary>
  /// Gets the path type.
  /// </summary>
  public PathUriTypes PathUriType
  {
    get
    {
      if (String.IsNullOrEmpty(this.SiteId) && String.IsNullOrEmpty(this.DriveId) && String.IsNullOrEmpty(this.FolderId) && String.IsNullOrEmpty(this.FileId))
      {
        return PathUriTypes.Root;
      }
      else if (!String.IsNullOrEmpty(this.SiteId) && string.IsNullOrEmpty(this.DriveId) && String.IsNullOrEmpty(this.FolderId) && String.IsNullOrEmpty(this.FileId))
      {
        return PathUriTypes.Site;
      }
      else if (!String.IsNullOrEmpty(this.SiteId) && !String.IsNullOrEmpty(this.DriveId) && String.IsNullOrEmpty(this.FolderId) && String.IsNullOrEmpty(this.FileId))
      {
        return PathUriTypes.Drive;
      }
      else if (!String.IsNullOrEmpty(this.SiteId) && !String.IsNullOrEmpty(this.DriveId) && !String.IsNullOrEmpty(this.FolderId) && String.IsNullOrEmpty(this.FileId))
      {
        return PathUriTypes.Folder;
      }
      else
      {
        return PathUriTypes.File;
      }
    }
  }

  ////public Boolean IsTopLevelPath()
  ////{    
  ////  return this.FolderPath == TOP_LEVEL_PATH.ToString();
  ////}

  /// <summary>
  /// Gets the full path as a string.
  /// </summary>
  public string FullPath
  {
    get
    {
      switch (this.PathUriType)
      {
        case PathUriTypes.Root:
          return "";

        case PathUriTypes.Site:
          return $"{this.SiteId}";

        case PathUriTypes.Drive:
          return $"{this.SiteId}{PATH_DELIMITER}{this.DriveId}";

        case PathUriTypes.Folder:
          return $"{this.SiteId}{PATH_DELIMITER}{this.DriveId}{PATH_DELIMITER}{this.FolderId}";

        default:
          return $"{this.SiteId}{PATH_DELIMITER}{this.DriveId}{PATH_DELIMITER}{this.FolderId}{PATH_DELIMITER}{this.FileId}";
      }
    }
  }

  /// <summary>
  /// Returns an array containing the path segements that make up this path.
  /// </summary>
  public string[] Parts
  {
    get
    {
      return this.FullPath.Split(PathUri.PATH_DELIMITER, StringSplitOptions.RemoveEmptyEntries);
    }
  }

  /// <summary>
  /// Remove path delimiter from the end of the specified path, if present.
  /// </summary>
  /// <param name="path"></param>
  /// <returns></returns>
  public static string RemoveDelimiter(string path)
  {
    if (path.EndsWith(PATH_DELIMITER))
    {
      return path.TrimEnd(PATH_DELIMITER);
    }
    return path;
  }

  /// <summary>
  /// Returns a string representation of the path.  
  /// </summary>
  /// <remarks>
  /// This value should be used for debugging/logging purposes only.  Use the FullPath or EncodedPath methods to get a string representation of the path.
  /// </remarks>
  /// <returns></returns>
  public override string ToString()
  {
    return this.FullPath;
  }
}
