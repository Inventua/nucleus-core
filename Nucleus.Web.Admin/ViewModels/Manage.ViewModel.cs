using Nucleus.Abstractions.Models;

namespace Nucleus.Web.Admin.ViewModels;

public class Manage
{
  public IEnumerable<ControlPanelExtensionDefinition> Extensions { get; set; }
  public ControlPanelExtensionDefinition ControlPanelExtension { get; set; }
}
