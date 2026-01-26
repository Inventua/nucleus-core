using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using OtpNet;

namespace Nucleus.Modules.Account.MfaProviders.Models;

/// <summary>
/// Site settings for the Authenticator App MFA provider.
/// </summary>
[DisplayName("Authenticator App Settings")]
public class AuthenticatorAppSettings : MfaProviderSettings
{
  public class SettingsKeys
  {
    public const string SETTING_AUTHENTICATION_APP_ENCRYPTION_ALGORITHM = "mfa:authenticationapp:encryption-algorithm";
    public const string SETTING_AUTHENTICATION_APP_PREVIOUS_TIMESTEP_DELAY = "mfasetting:authenticationapp:previous-timestep-delay";
    public const string SETTING_AUTHENTICATION_APP_FUTURE_TIMESTEP_DELAY = "mfasetting:authenticationapp:future-timestep-delay";

    public const string SETTING_AUTHENTICATOR_APP_DIGITS = "mfa:authenticatorapp:digits";
    public const string SETTING_AUTHENTICATOR_APP_PERIOD = "mfa:authenticatorapp:period";
    public const string SETTING_AUTHENTICATOR_APP_QR_CODE_HEIGHT = "mfa:authenticatorapp:qr-code:height";
    public const string SETTING_AUTHENTICATOR_APP_QR_CODE_WIDTH = "mfa:authenticatorapp:qr-code:width";
  }
  public OtpHashMode EncryptionAlgorithm { get; set; } = OtpHashMode.Sha1;
  public int PreviousTimeStepDelay { get; set; } = 1;
  public int FutureTimeStepDelay { get; set; } = 1;

  public int Digits { get; set; } = 6;
  public int Period { get; set; } = 30;
  public int QrCodeHeight { get; set; } = 200;
  public int QrCodeWidth { get; set; } = 200;

  public override void GetSettings(Site site)
  {

    base.GetSettings(site);
    if (site.SiteSettings.TryGetValue(SettingsKeys.SETTING_AUTHENTICATION_APP_ENCRYPTION_ALGORITHM, out string algorithm))
    {
      this.EncryptionAlgorithm = MfaProviderExtensions.GetOtpHashMode(algorithm);
    }
    if (site.SiteSettings.TryGetValue(SettingsKeys.SETTING_AUTHENTICATION_APP_PREVIOUS_TIMESTEP_DELAY, out int previousTimeStepDelay))
    {
      this.PreviousTimeStepDelay = previousTimeStepDelay;
    }
    if (site.SiteSettings.TryGetValue(SettingsKeys.SETTING_AUTHENTICATION_APP_FUTURE_TIMESTEP_DELAY, out int futureTimeStepDelay))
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
    if (site.SiteSettings.TryGetValue(SettingsKeys.SETTING_AUTHENTICATOR_APP_QR_CODE_HEIGHT, out int qrCodeHeight))
    {
      this.QrCodeHeight = qrCodeHeight;
    }
    if (site.SiteSettings.TryGetValue(SettingsKeys.SETTING_AUTHENTICATOR_APP_QR_CODE_WIDTH, out int qrCodeWidth))
    {
      this.QrCodeWidth = qrCodeWidth;
    }
  }

  public override void SetSettings(Site site)
  {
    base.SetSettings(site);

    site.SiteSettings.TrySetValue(SettingsKeys.SETTING_AUTHENTICATION_APP_ENCRYPTION_ALGORITHM, this.EncryptionAlgorithm.ToString());
    site.SiteSettings.TrySetValue(SettingsKeys.SETTING_AUTHENTICATION_APP_PREVIOUS_TIMESTEP_DELAY, this.PreviousTimeStepDelay);
    site.SiteSettings.TrySetValue(SettingsKeys.SETTING_AUTHENTICATION_APP_FUTURE_TIMESTEP_DELAY, this.FutureTimeStepDelay);

    site.SiteSettings.TrySetValue(SettingsKeys.SETTING_AUTHENTICATOR_APP_DIGITS, this.Digits);
    site.SiteSettings.TrySetValue(SettingsKeys.SETTING_AUTHENTICATOR_APP_PERIOD, this.Period);
    site.SiteSettings.TrySetValue(SettingsKeys.SETTING_AUTHENTICATOR_APP_QR_CODE_HEIGHT, this.QrCodeHeight);
    site.SiteSettings.TrySetValue(SettingsKeys.SETTING_AUTHENTICATOR_APP_QR_CODE_WIDTH, this.QrCodeWidth);
  }

  public override string SiteSettingsView() => $"~/Extensions/Account/Views/MfaProvider/_AuthenticatorAppSettings.cshtml";
}
