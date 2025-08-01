using Nucleus.Abstractions.Models;

namespace Nucleus.Web.Admin.ViewModels;

public class Settings
{
  public IEnumerable<ControlPanelExtensionDefinition> Extensions { get; set; }
  public ControlPanelExtensionDefinition ControlPanelExtension { get; set; }
  public Boolean IsDevelopment { get; set; }
}
