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
    /// The email address which is associated with the MFA configuration.
    /// </summary>
    public const string EMAIL_ADDRESS = "mfa:usersetting:email:email_address";
  }

  public string EncryptedSecretKey { get; set; }

  public Guid Salt { get; set; }
   
  public string EmailAddress { get; set; }

  public override void GetSettings(UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    this.EncryptedSecretKey = userMfaProviderConfiguration.GetUserSettingValue(SettingsKeys.ENCRYPTED_SECRET_KEY);

    if (Guid.TryParse(userMfaProviderConfiguration.GetUserSettingValue(SettingsKeys.SALT), out Guid salt))
    {
      this.Salt = salt;
    }

    this.EmailAddress = userMfaProviderConfiguration.GetUserSettingValue(SettingsKeys.EMAIL_ADDRESS);
  }

  public override void SetSettings(UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    userMfaProviderConfiguration.SetUserSettingValue(SettingsKeys.ENCRYPTED_SECRET_KEY, this.EncryptedSecretKey);
    userMfaProviderConfiguration.SetUserSettingValue(SettingsKeys.SALT, this.Salt.ToString());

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

