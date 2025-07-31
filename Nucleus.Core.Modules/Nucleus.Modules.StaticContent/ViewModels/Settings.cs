using Nucleus.Abstractions.Models.FileSystem;

namespace Nucleus.Modules.StaticContent.ViewModels;

public class Settings : Models.Settings
{
  public File DefaultFile { get; set; }
}
