using Nucleus.Modules.Maps.MapProviders;
using System.Collections.Generic;

namespace Nucleus.Modules.Maps.ViewModels;

public class Viewer 
{
  public string MapProviderTypeName { get; set; }
  public int Height { get; set; }
  public int Width { get; set; }
  public List<Models.MapMarker> Markers { get; set; }
}
