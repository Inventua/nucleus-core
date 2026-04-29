using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Models;
using OtpNet;
using System;
using System.ComponentModel;

namespace Nucleus.Modules.Account.MfaProviders.AuthenticatorApp.Models;

/// <summary>
/// Site settings for the Authenticator App MFA provider.
/// </summary>
[DisplayName("Authenticator App Settings")]
public class UserSettings : MfaProviderUserSettingsBase
{
  private class SettingsKeys
  {
    /// <summary>
    /// Encrypted secret key
    /// </summary>
    public const string ENCRYPTED_SECRET_KEY = "mfa:authenticationapp:encrypted-secret-key";

    /// <summary>
    /// Encryption algorithm used to generate verification codes.
    /// </summary>
    public const string ALGORITHM = "mfa:authenticationapp:algorithm";

    /// <summary>
    /// Number of previous time steps to allow when verifying a one-time password.
    /// </summary>
    public const string PREVIOUS_TIMESTEP_DELAY = "mfasetting:authenticationapp:previous-timestep-delay";

    /// <summary>
    /// Number of future time steps to allow when verifying a one-time password.
    /// </summary>
    public const string FUTURE_TIMESTEP_DELAY = "mfasetting:authenticationapp:future-timestep-delay";

    /// <summary>
    /// Number of digits in the one-time password.
    /// </summary>
    public const string DIGITS = "mfa:authenticatorapp:digits";

    /// <summary>
    /// Time period (in seconds) that a one-time password is valid.
    /// </summary>
    public const string PERIOD = "mfa:authenticatorapp:period";
  }

  public string EncryptedSecretKey { get; set; }

  public OtpHashMode Algorithm { get; set; } = OtpHashMode.Sha1;

  public int PreviousTimeStepDelay { get; set; } = 1;

  public int FutureTimeStepDelay { get; set; } = 1;

  public int Digits { get; set; } = 6;

  public int Period { get; set; } = 30;

  public override void GetSettings(UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    this.EncryptedSecretKey = userMfaProviderConfiguration.GetUserSettingValue(SettingsKeys.ENCRYPTED_SECRET_KEY);

    string algorithm =  userMfaProviderConfiguration.GetUserSettingValue(SettingsKeys.ALGORITHM);
    if (System.Enum.TryParse<OtpHashMode>(algorithm, out OtpHashMode otpHashMode) ) 
    {
      this.Algorithm = otpHashMode;
    }
    
    this.Digits = Convert.ToInt32(userMfaProviderConfiguration.GetUserSettingValue(SettingsKeys.DIGITS));
    this.Period = Convert.ToInt32(userMfaProviderConfiguration.GetUserSettingValue(SettingsKeys.PERIOD));
    this.PreviousTimeStepDelay = userMfaProviderConfiguration.GetUserSettingValue(SettingsKeys.PREVIOUS_TIMESTEP_DELAY, 1);
    this.FutureTimeStepDelay = userMfaProviderConfiguration.GetUserSettingValue(SettingsKeys.FUTURE_TIMESTEP_DELAY, 1);
  }

  public override void SetSettings(UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    userMfaProviderConfiguration.SetUserSettingValue(SettingsKeys.ALGORITHM, this.Algorithm.ToString());
    userMfaProviderConfiguration.SetUserSettingValue(SettingsKeys.PREVIOUS_TIMESTEP_DELAY, this.PreviousTimeStepDelay);
    userMfaProviderConfiguration.SetUserSettingValue(SettingsKeys.FUTURE_TIMESTEP_DELAY, this.FutureTimeStepDelay);

    userMfaProviderConfiguration.SetUserSettingValue(SettingsKeys.DIGITS, this.Digits);
    userMfaProviderConfiguration.SetUserSettingValue(SettingsKeys.PERIOD, this.Period);
  }
}
