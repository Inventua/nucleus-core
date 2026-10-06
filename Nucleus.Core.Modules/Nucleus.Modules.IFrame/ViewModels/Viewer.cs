using System;
using System.Collections.Generic;

namespace Nucleus.Modules.IFrame.ViewModels;
public class Viewer : Models.Settings
{
  public string CustomStyles { get; set; } = string.Empty;
  public Boolean IsExternalUrl { get; set; } = false;

  public Dictionary<string, object> FrameAttributes { get; set; } = new();
}
