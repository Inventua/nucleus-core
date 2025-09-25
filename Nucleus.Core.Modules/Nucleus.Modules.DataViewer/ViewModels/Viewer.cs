namespace Nucleus.Modules.DataViewer.ViewModels;

/// <summary>
/// View model for the DataViewer Viewer view.
/// </summary>
public class Viewer : Models.Settings
{
  public Models.Results Results { get; set; } 
  public string Message { get; set; }
}
