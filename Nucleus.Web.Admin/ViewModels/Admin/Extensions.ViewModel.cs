using Nucleus.Abstractions.Models;

namespace Nucleus.Web.ViewModels.Admin;

public class Extensions
{
  public List<InstallSet> InstallSets { get; set; } = [];

  public string Title { get; set; } = "Installation Complete.";

  public List<string> Messages { get; } = [];
  public List<Abstractions.Models.Extensions.Package> InstalledExtensions { get; set; }

  public Dictionary<Guid, ExtensionComponents> ExtensionsUsage { get; set; } = [];

  public Abstractions.Models.Configuration.StoreOptions StoreOptions { get; set; }

  public Abstractions.Models.Configuration.Store SelectedStore { get; set; }

  public string SelectedStoreUrl { get; set; }

  public ExtensionsStoreSettings StoreSettings { get; set; }
  public Boolean IsOwnerAssigned { get; set; }

  public string SubscriptionName { get; set; }
  public string Username { get; set; }
  public string Password { get; set; }

  public string StoreUrl { get; set; }

  public class InstallSet
  {
    public Nucleus.Abstractions.Models.Extensions.Package Package { get; set; }

    public string Readme { get; set; }
    public string License { get; set; }
    public string FileId { get; set; }
    public IEnumerable<HelpLink> HelpLinks { get; set; }
  }

  public class HelpLink
  {
    public string Text { get; set; }
    public string Url { get; set; }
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
