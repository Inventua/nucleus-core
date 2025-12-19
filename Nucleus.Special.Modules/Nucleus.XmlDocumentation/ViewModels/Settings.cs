using System;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.FileSystem;

namespace Nucleus.XmlDocumentation.ViewModels;

public class Settings
{
  public Folder DocumentationFolder { get; set; }
  public Boolean DefaultOpen { get; set; }

  public Content WelcomeMessage { get; set; }
}
