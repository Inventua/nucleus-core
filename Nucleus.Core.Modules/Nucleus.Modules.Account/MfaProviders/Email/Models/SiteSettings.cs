using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using OtpNet;
using System.ComponentModel;
using System;

namespace Nucleus.Modules.Account.MfaProviders.Email.Models;

/// <summary>
/// Site settings for the Authenticator App MFA provider.
/// </summary>
[DisplayName("Email Settings")]
public class SiteSettings : MfaProviderSiteSettings
{
  private class SettingsKeys
  {
    public const string SETTING_EMAIL_MFA_ALGORITHM = "mfa:sitesetting:email:algorithm";
    public const string SETTING_EMAIL_MFA_PREVIOUS_TIMESTEP_DELAY = "mfa:sitesetting:email:previous-timestep-delay";
    public const string SETTING_EMAIL_MFA_FUTURE_TIMESTEP_DELAY = "mfa:sitesetting:email:future-timestep-delay";

    public const string SETTING_EMAIL_MFA_DIGITS = "mfa:sitesetting:email:digits";
    public const string SETTING_EMAIL_MFA_PERIOD = "mfa:sitesetting:email:period";

    public const string SETTING_EMAIL_MFA_MAIL_TEMPLATE_ID = "mfa:sitesetting:email:mail-template-id";
  }

  public override string ProviderName => "email";

  public OtpHashMode Algorithm { get; set; } = OtpHashMode.Sha1;
  
  public int PreviousTimeStepDelay { get; set; } = 1;

  public int FutureTimeStepDelay { get; set; } = 1;

  public int Digits { get; set; } = 6;

  public int Period { get; set; } = 600; // 10 minutes

  public Guid MailTemplateId { get; set; }



  public override void GetSettings(Site site)
  {
    base.GetSettings(site);

    if (site.SiteSettings.TryGetValue(SettingsKeys.SETTING_EMAIL_MFA_MAIL_TEMPLATE_ID, out Guid mailTemplateId))
    {
      this.MailTemplateId = mailTemplateId;
    }

    if (site.SiteSettings.TryGetValue(SettingsKeys.SETTING_EMAIL_MFA_ALGORITHM, out string algorithm))
    {
      if (System.Enum.TryParse<OtpHashMode>(algorithm, out OtpHashMode otpHashMode))
      {
        this.Algorithm = otpHashMode;
      }
    }

    if (site.SiteSettings.TryGetValue(SettingsKeys.SETTING_EMAIL_MFA_PREVIOUS_TIMESTEP_DELAY, out int previousTimeStepDelay))
    {
      this.PreviousTimeStepDelay = previousTimeStepDelay;
    }

    if (site.SiteSettings.TryGetValue(SettingsKeys.SETTING_EMAIL_MFA_FUTURE_TIMESTEP_DELAY, out int futureTimeStepDelay))
    {
      this.FutureTimeStepDelay = futureTimeStepDelay;
    }

    if (site.SiteSettings.TryGetValue(SettingsKeys.SETTING_EMAIL_MFA_DIGITS, out int digits))
    {
      this.Digits = digits;
    }

    if (site.SiteSettings.TryGetValue(SettingsKeys.SETTING_EMAIL_MFA_PERIOD, out int period))
    {
      this.Period = period;
    }
  }

  public override void SetSettings(Site site)
  {
    base.SetSettings(site);

    site.SiteSettings.TrySetValue(SettingsKeys.SETTING_EMAIL_MFA_MAIL_TEMPLATE_ID, this.MailTemplateId);

    site.SiteSettings.TrySetValue(SettingsKeys.SETTING_EMAIL_MFA_ALGORITHM, this.Algorithm.ToString());
    site.SiteSettings.TrySetValue(SettingsKeys.SETTING_EMAIL_MFA_PREVIOUS_TIMESTEP_DELAY, this.PreviousTimeStepDelay);
    site.SiteSettings.TrySetValue(SettingsKeys.SETTING_EMAIL_MFA_FUTURE_TIMESTEP_DELAY, this.FutureTimeStepDelay);

    site.SiteSettings.TrySetValue(SettingsKeys.SETTING_EMAIL_MFA_DIGITS, this.Digits);
    site.SiteSettings.TrySetValue(SettingsKeys.SETTING_EMAIL_MFA_PERIOD, this.Period);
  }

}
