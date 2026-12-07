using Nucleus.Abstractions.Models;

namespace Nucleus.Web.Admin.ViewModels;

public class Manage
{
  public SiteGroup SiteGroup { get; set; }
  public string PrimarySiteName { get; set; }

  public ControlPanelExtensionDefinition ControlPanelExtension { get; set; }

  public IEnumerable<KeyValuePair<string, IEnumerable<ManageIcon>>> Icons { get; set; }
}
