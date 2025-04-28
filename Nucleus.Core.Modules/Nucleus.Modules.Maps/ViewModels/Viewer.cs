using System.Collections.Generic;

namespace Nucleus.Modules.Maps.ViewModels;

public class Viewer 
{  
  public Models.Settings MapSettings { get; set; }

  /// <summary>
  /// Property used to retrieve common and provider-specific settings based on selected value.
  /// </summary>
  public string MapProviderTypeName { get; set; }
  ////public int Height { get; set; }
  ////public int Width { get; set; }
  ////public Boolean ShowLegend { get; set; }
  ////public string LegendHeading { get; set; }

  public IEnumerable<Models.MapMarker> Markers { get; set; }
}
