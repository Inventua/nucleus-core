using System.Collections.Generic;

namespace Nucleus.Modules.Maps.ViewModels;

public class Viewer 
{  
  public Models.Settings MapSettings { get; set; }

  /// <summary>
  /// 
  /// </summary>
  public string MapProviderTypeName { get; set; }
  ////public int Height { get; set; }
  ////public int Width { get; set; }
  ////public Boolean ShowLegend { get; set; }
  ////public string LegendHeading { get; set; }

  public IEnumerable<Models.MapMarker> Markers { get; set; }
}
