using Nucleus.Abstractions.Models;

namespace Nucleus.Web.Admin.ViewModels.Extensions;

public class Wizard : ExtensionStoreSettings
{
  public List<InstallSet> SelectedPackages { get; set; } = [];

  public IEnumerable<Abstractions.Models.Extensions.Package> InstalledExtensions { get; set; }

  public List<Index.AvailableUpgrade> AvailableUpgrades { get; set; } = [];

  //public class AvailableUpgrade
  //{
  //  public Guid Id { get; set; }
  //  public String Name { get; set; }
  //  public Guid ProductId { get; set; }
  //  public Guid ManifestPackageId { get; set; }

  //  public String Version { get; set; }
  //  public string CompatibilityMinVersion { get; set; }
  //  public string CompatibilityMaxVersion { get; set; }

  //  public Boolean Enabled { get; set; }

  //  public Boolean Selected { get; set; }
  //}

  public class InstallSet
  {
    public InstallSet()
    {

    }

    public InstallSet(Abstractions.Models.Extensions.PackageResult result)
    {
      this.IsValid = result.IsValid;

      this.FileId = result.FileId;
      this.Package = result.Package;
      this.SignatureValidation = result.SignatureValidation;
      this.Readme = result.Readme;
      this.License = result.License;
      this.HelpLinks = GetHelpLinks(result.Package);
      this.Messages = result.Messages;
    }

    public Boolean IsValid { get; init; }

    public Nucleus.Abstractions.Models.Extensions.Package Package { get; set; }

    public string Readme { get; init; }
    public string License { get; init; }
    public string FileId { get; init; }
    public IEnumerable<HelpLink> HelpLinks { get; init; }
    public Nucleus.Abstractions.Models.Extensions.PackageResult.SignatureResult SignatureValidation { get; init; } = new();
    public string SignedBy { get; init; }    

    public List<string> Messages { get; init; } = [];
  }

  private static IEnumerable<HelpLink> GetHelpLinks(Nucleus.Abstractions.Models.Extensions.Package package)
  {
    if (package == null || package.components == null)
    {
      return [];
    }

    IEnumerable<HelpLink> moduleHelpLinks = package.components
      .SelectMany
      (
        component =>
          component.Items.OfType<Abstractions.Models.Extensions.ModuleDefinition>()

      )
      .Where(mod => !String.IsNullOrEmpty(mod.helpUrl))
      .Select(mod => new HelpLink() { Text = mod.friendlyName + " (module)", Url = mod.helpUrl });

    IEnumerable<HelpLink> controlPanelHelpLinks =
        package.components.SelectMany
        (
          component =>
            component.Items.OfType<Abstractions.Models.Extensions.ControlPanelExtensionDefinition>()
        )
        .Where(cp => !String.IsNullOrEmpty(cp.helpUrl))
        .Select(cp => new HelpLink() { Text = cp.friendlyName + " (control panel extension)", Url = cp.helpUrl });

    return moduleHelpLinks.Concat(controlPanelHelpLinks);
  }

  public class HelpLink
  {
    public string Text { get; set; }
    public string Url { get; set; }
  }
}
