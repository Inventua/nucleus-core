using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models.FileSystem;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Nucleus.Modules.Media.ViewModels
{
  public class Viewer : Models.Settings
  {
    public enum MediaTypes
    {
      None,
      Generic,
      Video,
      Image,
      PDF,
      YouTube
    }

    public Boolean PermissionDenied { get; set; }

    public MediaTypes SelectedItemType { get; set; }

    public string AspectRatio { get; set; }

    public string SourceUrl { get; set; }

    /// <summary>
    /// Return SourceUrl with query removed, if it is an absolute Url, or an empty string if not. This value is used when adding an 
    /// allowed source to the Content Security Policy.
    /// </summary>
    /// <returns></returns>
    public string AllowedUrl()
    {
      if (Uri.TryCreate(this.SourceUrl, UriKind.Absolute, out Uri uri))
      {
        return uri.GetLeftPart(UriPartial.Path);       
      }
      else
      {
        return "";
      }
    }
  }
}
