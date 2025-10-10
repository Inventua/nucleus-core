using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace Nucleus.Extensions.SharePointFileSystemProvider
{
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

    private static char[] DirectorySeparators = new[] { System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar };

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
    /// Folder Id component of the path.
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
    /// Creae a PathUri for a folder.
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
    /// <param name="folderId">Item path</param>
    /// <param name="fileId">Item key</param>
    public PathUri(string siteId, string driveId, string folderId, string fileId)
    {
      this.SiteId = siteId;
      this.DriveId = driveId;
      this.FolderId = folderId;
      this.FileId = fileId;
    }


    ///// <summary>
    ///// Constructor
    ///// </summary>
    ///// <param name="Path">String representation of the path</param>
    //public PathUri(string path) : this(path, false) { }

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

    ///// <summary>
    ///// Gets the file name component of the path.  
    ///// </summary>
    ///// <remarks>
    ///// This method returns a result for paths of type File.  Other path types return an empty string.
    ///// </remarks>
    //public string FileName
    //{
    //  get
    //  {
    //    if (this.PathUriType == PathUriTypes.File)
    //    {
    //      return RemoveDelimiter(this.Parts.Last());
    //    }
    //    else
    //    {
    //      return string.Empty;
    //    }
    //  }
    //}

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

    //public string RelativePath
    //{
    //  get
    //  {
    //    string path = this.FullPath;

    //    if (String.IsNullOrEmpty(path))
    //    {
    //      return path;
    //    }
    //    else
    //    {
    //      return Normalize(path).Trim(PATH_DELIMITER);
    //    }
    //  }
    //}

    //private string Normalize(string path)
    //{
    //  return System.IO.Path.TrimEndingDirectorySeparator(path.Replace(System.IO.Path.DirectorySeparatorChar, PATH_DELIMITER));
    //}

    /// <summary>
    /// Gets the parent path for the path.
    /// </summary>
    public PathUri Parent
    {
      get
      {
        if (this.FullPath == PATH_DELIMITER.ToString())
        {
          // this is the top-level "root", return "self"
          return this;
        }
        else
        {
          string path = this.FullPath.TrimStart(PATH_DELIMITER);
          int parentPathEnd = path.LastIndexOf(PathUri.PATH_DELIMITER, path.Length - 2);
          return new PathUri(path.Substring(0, parentPathEnd + 1), true);
        }
      }
    }

    ///// <summary>
    ///// Return the last part of the path (after the last delimiter), removing any trailing delimiter first.
    ///// </summary>
    ///// <param name="path"></param>
    ///// <returns></returns>
    //public string DisplayName
    //{
    //  get
    //  {
    //    string normalizedPath = Normalize(System.IO.Path.TrimEndingDirectorySeparator(this.FullPath));
    //    int position = normalizedPath.LastIndexOf(PATH_DELIMITER);

    //    if (position < 0)
    //    {
    //      return normalizedPath;
    //    }
    //    else
    //    {
    //      return normalizedPath.Substring(position + 1);
    //    }
    //  }
    //}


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
}
