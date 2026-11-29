using Nucleus.Abstractions.Models.Configuration;

namespace Nucleus.Web.Admin.Controllers.Shared;

public static class FileExtensions
{
  public static string FriendlyName(this Nucleus.Abstractions.Models.FileSystem.FileSystemItem item, List<AllowedFileType> allowedFileTypes)
  {
    if (item is Abstractions.Models.FileSystem.File file)
    {
      AllowedFileType found = allowedFileTypes
      .Where(ft => ft.FileExtensions.Contains(System.IO.Path.GetExtension(file?.Name), StringComparer.OrdinalIgnoreCase))
      .FirstOrDefault();

      return string.IsNullOrEmpty(found?.Name) ? $"{System.IO.Path.GetExtension(file.Name)} file" : found.Name;
    }
    else
    {
      return "Folder";
    }
  }
}
