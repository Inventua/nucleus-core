using System;
using System.ComponentModel.DataAnnotations;
using Nucleus.Abstractions.Models;

namespace Nucleus.Modules.Maps.Models;

public class MapMarker : ModelBase
{
  private class SettingsKeys
  {
    public const string MAP_MARKERS_MAP_PROVIDER = "mapmarkers:mapprovider";

    public const string MAP_MARKERS_LABEL = "mapmarkers:label";
    public const string MAP_MARKERS_SIZE = "mapmarkers:size";
    public const string MAP_MARKERS_COLOR = "mapmarkers:color";
    public const string MAP_MARKERS_LONGITUDE = "mapmarkers:longitude";
    public const string MAP_MARKERS_LATITUDE = "mapmarkers:latitude";
  }

  public enum MarkerSizes
  {
    [Display(Name = "Tiny")] Tiny = 1,
    Small = 2,
    [Display(Name = "Normal")] Mid = 3
  }

  public Guid Id { get; set; }

  [RegularExpression("^[A-Z0-9]$", ErrorMessage = "Label can only be a single uppercase alphanumeric character.")]
  public string Label { get; set; }  
  public string Legend { get; set; }

  public MarkerSizes Size { get; set; } = MarkerSizes.Mid;
  
  public string Color { get; set; } = "#000000";

  public double Longitude { get; set; }
  public double Latitude { get; set; }

}
