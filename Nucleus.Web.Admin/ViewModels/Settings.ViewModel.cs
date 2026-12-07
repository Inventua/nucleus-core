using Nucleus.Abstractions.Models;

namespace Nucleus.Web.Admin.ViewModels;

public class Settings
{
  //public IEnumerable<ControlPanelExtensionDefinition> Extensions { get; set; }

  //public IEnumerable<KeyValuePair<string, IOrderedEnumerable<ControlPanelExtensionDefinition>>> GroupedExtensions { get; set; }
  public IEnumerable<KeyValuePair<string, IEnumerable<ManageIcon>>> Icons { get; set; }

  public ControlPanelExtensionDefinition ControlPanelExtension { get; set; }
  
}
