using Nucleus.Abstractions.Models;

namespace Nucleus.Web.Admin.ViewModels.Extensions;

public class Index : ExtensionStoreSettings
{
  public string Message { get; set; } 

  public IEnumerable<Abstractions.Models.Extensions.Package> InstalledExtensions { get; set; }

  public List<AvailableUpgrade> AvailableUpgrades { get; set; } = [];

  public Dictionary<Guid, ExtensionComponents> ExtensionsUsage { get; set; } = [];

  public class AvailableUpgrade
  {
    public Guid Id { get; set; }
    public String Name { get; set; }
    public Guid ProductId { get; set; }
    public Guid ManifestPackageId { get; set; }

    public String Version { get; set; }
    public string CompatibilityMinVersion { get; set; }
    public string CompatibilityMaxVersion { get; set; }

    public Boolean Enabled { get; set; }

    public Boolean Selected { get; set; }
  }

  public class ExtensionComponents
  {
    public List<ExtensionComponentUsage> Layouts { get; set; } = [];

    public List<ExtensionComponentUsage> Containers { get; set; } = [];

    public List<ExtensionComponentUsage> Modules { get; set; } = [];

    public List<ExtensionComponentUsage> ControlPanelExtensions { get; set; } = [];

    public int PageCount { get => this.Layouts.Sum(item => item.Pages.Count) + this.Containers.Sum(item => item.Pages.Count) + this.Modules.Sum(item => item.Pages.Count) + this.ControlPanelExtensions.Sum(item => item.Pages.Count); }
  }

  public class ExtensionComponentUsage
  {
    public Guid Id { get; set; }
    public string Name { get; set; }
    public List<Page> Pages { get; set; } = [];
    public string Message { get; set; }

    public ExtensionComponentUsage(Guid id, string name)
    {
      this.Id = id;
      this.Name = name;
    }

    public ExtensionComponentUsage(Guid id, string name, List<Page> pages)
    {
      this.Id = id;
      this.Name = name;
      this.Pages = pages;
    }
  }
}
