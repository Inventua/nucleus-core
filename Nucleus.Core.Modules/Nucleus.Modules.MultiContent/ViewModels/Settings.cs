using System.Collections.Generic;
using Nucleus.Abstractions.Models;

namespace Nucleus.Modules.MultiContent.ViewModels;

public class Settings : Models.Settings
{
  public List<Content> Contents { get; set; }
  public List<string> Layouts { get; set; }
}
