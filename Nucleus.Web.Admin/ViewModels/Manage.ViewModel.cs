using Nucleus.Abstractions.Models;

namespace Nucleus.Web.Admin.ViewModels;

public class Manage
{
  public SiteGroup SiteGroup { get; set; }
  public string PrimarySiteName { get; set; }

  public IEnumerable<ControlPanelExtensionDefinition> Extensions { get; set; }
  public IEnumerable<KeyValuePair<string, IOrderedEnumerable<ControlPanelExtensionDefinition>>> GroupedExtensions { get; set; }

  public ControlPanelExtensionDefinition ControlPanelExtension { get; set; }
}
