using Nucleus.Abstractions.Models;
using Nucleus.Extensions;

namespace Nucleus.Modules.Account.MfaProviders.Models;

/// <summary>
/// Site setting class for the Email MFA provider.
/// </summary>
public class EmailSettings : MfaProviderSettings
{
  private class SettingsKeys
  {
    public const string SETTING_EMAIL_EMAIL_ADDRESS = "mfa:email:email_address";
    
  }

  public string EmailAddress { get; set; }

  public override void GetSettings(Site site)
  {
    base.GetSettings(site);
    if (site.SiteSettings.TryGetValue(SettingsKeys.SETTING_EMAIL_EMAIL_ADDRESS, out string emailAddress))
    { 
      this.EmailAddress = emailAddress;
    }
  }

  public override void SetSettings(Site site)
  {
    base.SetSettings(site);
    site.SiteSettings.TrySetValue(SettingsKeys.SETTING_EMAIL_EMAIL_ADDRESS, this.EmailAddress);
  }

  public override string SiteSettingsView() => $"~/Extensions/Account/Views/MfaProvider/_AuthenticatorAppSettings.cshtml";
  //public override string SiteSettingsView() => $"~/Extensions/Account/Views/MfaProvider/_EmailSettings.cshtml";

}

