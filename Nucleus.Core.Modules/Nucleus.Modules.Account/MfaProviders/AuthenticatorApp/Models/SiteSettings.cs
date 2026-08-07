using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using OtpNet;
using System.ComponentModel.DataAnnotations;

namespace Nucleus.Modules.Account.MfaProviders.AuthenticatorApp.Models;

public class SiteSettings : MfaProviderSiteSettings
{
  public class SettingsKeys
  {
    public const string SETTING_AUTHENTICATOR_APP_ALGORITHM = "mfa:sitesetting:authenticationapp:algorithm";
    public const string SETTING_AUTHENTICATOR_APP_PREVIOUS_TIMESTEP_DELAY = "mfa:sitesetting:authenticationapp:previous-timestep-delay";
    public const string SETTING_AUTHENTICATOR_APP_FUTURE_TIMESTEP_DELAY = "mfa:sitesetting:authenticationapp:future-timestep-delay";

    public const string SETTING_AUTHENTICATOR_APP_DIGITS = "mfa:sitesetting:authenticatorapp:digits";
    public const string SETTING_AUTHENTICATOR_APP_PERIOD = "mfa:sitesetting:authenticatorapp:period";
  }

  public OtpHashMode Algorithm { get; set; } = OtpHashMode.Sha1;

  public int PreviousTimeStepDelay { get; set; } = 1;

  public int FutureTimeStepDelay { get; set; } = 1;

  [Range(minimum: 4, maximum: 10, ErrorMessage = "Digits must be between 4 and 10.")]
  public int Digits { get; set; } = 6;

  [Range(minimum: 30, maximum: 90, ErrorMessage = "Period must be between 30 and 90.")]
  public int Period { get; set; } = 30;

  public override string ProviderName => "authenticatorapp";

  public override void GetSettings(Site site)
  {
    base.GetSettings(site);

    if (site.SiteSettings.TryGetValue(SettingsKeys.SETTING_AUTHENTICATOR_APP_ALGORITHM, out string algorithm))
    {
      if (System.Enum.TryParse<OtpHashMode>(algorithm, out OtpHashMode otpHashMode))
      {
        this.Algorithm = otpHashMode;
      }
    }
    if (site.SiteSettings.TryGetValue(SettingsKeys.SETTING_AUTHENTICATOR_APP_PREVIOUS_TIMESTEP_DELAY, out int previousTimeStepDelay))
    {
      this.PreviousTimeStepDelay = previousTimeStepDelay;
    }
    if (site.SiteSettings.TryGetValue(SettingsKeys.SETTING_AUTHENTICATOR_APP_FUTURE_TIMESTEP_DELAY, out int futureTimeStepDelay))
    {
      this.FutureTimeStepDelay = futureTimeStepDelay;
    }

    if (site.SiteSettings.TryGetValue(SettingsKeys.SETTING_AUTHENTICATOR_APP_DIGITS, out int digits))
    {
      this.Digits = digits;
    }
    if (site.SiteSettings.TryGetValue(SettingsKeys.SETTING_AUTHENTICATOR_APP_PERIOD, out int period))
    {
      this.Period = period;
    }
  }

  public override void SetSettings(Site site)
  {
    base.SetSettings(site);

    site.SiteSettings.TrySetValue(SettingsKeys.SETTING_AUTHENTICATOR_APP_ALGORITHM, this.Algorithm.ToString().ToUpper());
    site.SiteSettings.TrySetValue(SettingsKeys.SETTING_AUTHENTICATOR_APP_PREVIOUS_TIMESTEP_DELAY, this.PreviousTimeStepDelay);
    site.SiteSettings.TrySetValue(SettingsKeys.SETTING_AUTHENTICATOR_APP_FUTURE_TIMESTEP_DELAY, this.FutureTimeStepDelay);

    site.SiteSettings.TrySetValue(SettingsKeys.SETTING_AUTHENTICATOR_APP_DIGITS, this.Digits);
    site.SiteSettings.TrySetValue(SettingsKeys.SETTING_AUTHENTICATOR_APP_PERIOD, this.Period);
  }
}
