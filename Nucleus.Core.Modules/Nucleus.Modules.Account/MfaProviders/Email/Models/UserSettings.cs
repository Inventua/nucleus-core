using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Models;
using OtpNet;
using System;

namespace Nucleus.Modules.Account.MfaProviders.Email.Models;

/// <summary>
/// Site setting class for the Email MFA provider.
/// </summary>
public class UserSettings : MfaProviderUserSettings
{
  private class SettingsKeys
  {
    /// <summary>
    /// Encrypted secret key
    /// </summary>
    public const string ENCRYPTED_SECRET_KEY = "mfa:usersetting:email:encrypted-secret-key";

    /// <summary>
    /// Represents the key used to store the email salt value in user settings for multi-factor authentication
    /// providers.
    /// </summary>
    public const string SALT = "mfa:usersetting:email:salt";

    /// <summary>
    /// Algorithm used to generate verification codes.
    /// </summary>
    public const string ALGORITHM = "mfa:usersetting:email:algorithm";

    /// <summary>
    /// Number of digits in the one-time password.
    /// </summary>
    public const string DIGITS = "mfa:usersetting:email:digits";

    /// <summary>
    /// Time period (in seconds) that a one-time password is valid.
    /// </summary>
    public const string PERIOD = "mfa:usersetting:email:period";

    /// <summary>
    /// Number of previous time steps to allow when verifying a one-time password.
    /// </summary>
    public const string PREVIOUS_TIMESTEP_DELAY = "mfa:usersetting:email:previous-timestep-delay";

    /// <summary>
    /// Number of future time steps to allow when verifying a one-time password.
    /// </summary>
    public const string FUTURE_TIMESTEP_DELAY = "mfa:usersetting:email:future-timestep-delay";

    /// <summary>
    /// The email address which is associated with the MFA configuration.
    /// </summary>
    public const string EMAIL_ADDRESS = "mfa:usersetting:email:email_address";
  }

  public string EncryptedSecretKey { get; set; }
  public Guid Salt { get; set; }

  public OtpHashMode Algorithm { get; set; } = OtpHashMode.Sha512;

  public int PreviousTimeStepDelay { get; set; } = 3;  // emails take longer to receive, so allow more time steps by default

  public int FutureTimeStepDelay { get; set; } = 1;

  public int Digits { get; set; } = 6;

  public int Period { get; set; } = 600; // 10 minutes, since email delivery can be slow and users may not check their email immediately

  public string EmailAddress { get; set; }

  public override void GetSettings(UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    this.EncryptedSecretKey = userMfaProviderConfiguration.GetUserSettingValue(SettingsKeys.ENCRYPTED_SECRET_KEY);

    if (Guid.TryParse(userMfaProviderConfiguration.GetUserSettingValue(SettingsKeys.SALT), out Guid salt))
    {
      this.Salt = salt;
    }

    string algorithm = userMfaProviderConfiguration.GetUserSettingValue(SettingsKeys.ALGORITHM);
    if (System.Enum.TryParse<OtpHashMode>(algorithm, out OtpHashMode otpHashMode))
    {
      this.Algorithm = otpHashMode;
    }
    this.Digits = userMfaProviderConfiguration.GetUserSettingValue(SettingsKeys.DIGITS, this.Digits);
    this.Period = userMfaProviderConfiguration.GetUserSettingValue(SettingsKeys.PERIOD, this.Period);
    this.PreviousTimeStepDelay = userMfaProviderConfiguration.GetUserSettingValue(SettingsKeys.PREVIOUS_TIMESTEP_DELAY, this.PreviousTimeStepDelay);
    this.FutureTimeStepDelay = userMfaProviderConfiguration.GetUserSettingValue(SettingsKeys.FUTURE_TIMESTEP_DELAY, this.FutureTimeStepDelay);

    this.EmailAddress = userMfaProviderConfiguration.GetUserSettingValue(SettingsKeys.EMAIL_ADDRESS);
  }

  public override void SetSettings(UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    userMfaProviderConfiguration.SetUserSettingValue(SettingsKeys.ENCRYPTED_SECRET_KEY, this.EncryptedSecretKey);
    userMfaProviderConfiguration.SetUserSettingValue(SettingsKeys.SALT, this.Salt.ToString());

    userMfaProviderConfiguration.SetUserSettingValue(SettingsKeys.ALGORITHM, this.Algorithm.ToString());
    userMfaProviderConfiguration.SetUserSettingValue(SettingsKeys.DIGITS, this.Digits);
    userMfaProviderConfiguration.SetUserSettingValue(SettingsKeys.PERIOD, this.Period);
    userMfaProviderConfiguration.SetUserSettingValue(SettingsKeys.PREVIOUS_TIMESTEP_DELAY, this.PreviousTimeStepDelay);
    userMfaProviderConfiguration.SetUserSettingValue(SettingsKeys.FUTURE_TIMESTEP_DELAY, this.FutureTimeStepDelay);

    userMfaProviderConfiguration.SetUserSettingValue(SettingsKeys.EMAIL_ADDRESS, this.EmailAddress);
  }

  public void SetSecretKey(Site site, string secretKey)
  {
    if (this.Salt == Guid.Empty)
    {
      this.Salt = Guid.NewGuid();
    }

    this.EncryptedSecretKey = Encryption.Encrypt(site, this.Salt, secretKey);
  }

  public string GetSecretKey(Site site)
  {
    return Encryption.Decrypt(site, this.Salt, this.EncryptedSecretKey);
  }
}

