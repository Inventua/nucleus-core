using System;
using Nucleus.Abstractions.Models.FileSystem;

namespace Nucleus.Web.ViewModels.User;

public class FileSelector
{
  public string Pattern { get; set; }

  public File File { get; set; }

  public Boolean ShowSelectAnother { get; set; } = true;

  public string NoFilesMessage { get; set; } = "(no files)";

  public Boolean ShowImagePreview { get; set; }

  public Boolean ShowUpload { get; set; }

  public string UploadFilter { get; set; }

}
