using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Net.Codecrete.QrCodeGenerator;
using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using OtpNet;

namespace Nucleus.Modules.Account.MfaProviders.AuthenticatorApp;

[DisplayName("Authenticator App")]
[Description("Third-party identity provider offering an extra layer of security.")]
public class AuthenticatorAppMfaProvider : MfaProvider
{
  private const int PREVIOUS_TIME_STEP_DELAY_DEFAULT = 1;
  private const int FUTURE_TIME_STEP_DELAY_DEFAULT = 1;

  public override Task<ActionResult> BeginChallenge(Controller controller, string returnUrl, Guid sessionId)
  {
    //UserMfaProviderConfiguration userMfaProviderConfiguration = await this.GetUserMfaProviderConfiguration(user, userMfaConfigurationId);

    return Task.FromResult<ActionResult>
    (
      controller.View("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/Challenge.cshtml",
        new ViewModels.AuthenticatorAppChallenge
        {
          SessionId = sessionId,
          ReturnUrl = returnUrl
        })
    );
  }

  public override Task<UserMfaProviderConfiguration> CreateConfiguration(Site site, User user)
  {
    UserMfaProviderConfiguration userMfaProviderConfiguration = this.CreateUserMfaProviderConfiguration(user);

    return Task.FromResult(userMfaProviderConfiguration);
  }

  public override Task<ActionResult> BeginAddConfiguration(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaConfiguration)
  {
    return Task.FromResult<ActionResult>
    (
      controller.View("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/Settings.cshtml",
        new ViewModels.AuthenticatorAppSettings
        {
          MfaConfigurationId = userMfaConfiguration.Id,
          QrCodeAsSvg = SetupQrCode(site, user, userMfaConfiguration) // Generated QR code as SVG
        })
    );
  }

  public override Task<ActionResult> BeginResetConfiguration(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaConfiguration)
  {
    return Task.FromResult<ActionResult>
    (
      controller.View("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/Settings.cshtml",
        new ViewModels.AuthenticatorAppSettings
        {
          MfaConfigurationId = userMfaConfiguration.Id,
          QrCodeAsSvg = SetupQrCode(site, user, userMfaConfiguration) // Generated QR code as SVG
        })
    );
  }

  public override Task<ActionResult> BeginCompleteConfiguration(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaConfiguration)
  {
    return Task.FromResult<ActionResult>
    (
      controller.View("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/Settings.cshtml",
        new ViewModels.AuthenticatorAppSettings
        {
          MfaConfigurationId = userMfaConfiguration.Id,
          QrCodeAsSvg = SetupQrCode(site, user, userMfaConfiguration) // Generated QR code as SVG
        })
    );
  }

  public override Task<Boolean> VerifyResponse(string oneTimePassword, UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    return Task.FromResult(VerifyTotp(oneTimePassword, userMfaProviderConfiguration));
  }

  /// <summary>
  /// Creates a new UserMfaProviderConfiguration object with default settings.
  /// </summary>
  /// <param name="user"></param>
  /// <returns></returns>
  private UserMfaProviderConfiguration CreateUserMfaProviderConfiguration(User user)
  {
    UserMfaProviderConfiguration userMfaProviderConfiguration = new()
    {
      ProviderTypeName = this.GetType().ShortTypeName()
    };

    string secretKey = GetMfaSettingValue(userMfaProviderConfiguration, MfaProvider.MfaProviderSettingKeys.MFA_SETTING_ENCRYPTED_SECRET_KEY, OtpNet.Base32Encoding.ToString(System.Text.Encoding.UTF8.GetBytes(Guid.NewGuid().ToString())));
    string encryptionAlgorithm = GetMfaSettingValue(userMfaProviderConfiguration, MfaProvider.MfaProviderSettingKeys.MFA_SETTING_ENCRYPTION_ALGORITHM, "SHA1");
    int totpDigits = GetMfaSettingValue(userMfaProviderConfiguration, MfaProvider.MfaProviderSettingKeys.MFA_SETTING_DIGITS, 6);
    totpDigits = (totpDigits != 6 || totpDigits != 8) ? 6 : totpDigits;

    int totpPeriod = GetMfaSettingValue(userMfaProviderConfiguration, MfaProvider.MfaProviderSettingKeys.MFA_SETTING_PERIOD, 30);
    totpPeriod = (totpPeriod != 30 || totpPeriod != 60) ? 30 : totpPeriod;

    userMfaProviderConfiguration.Settings.Add(AddMfaSetting(MfaProvider.MfaProviderSettingKeys.MFA_SETTING_ENCRYPTED_SECRET_KEY, secretKey));
    userMfaProviderConfiguration.Settings.Add(AddMfaSetting(MfaProvider.MfaProviderSettingKeys.MFA_SETTING_ENCRYPTION_ALGORITHM, encryptionAlgorithm));
    userMfaProviderConfiguration.Settings.Add(AddMfaSetting(MfaProvider.MfaProviderSettingKeys.MFA_SETTING_DIGITS, totpDigits));
    userMfaProviderConfiguration.Settings.Add(AddMfaSetting(MfaProvider.MfaProviderSettingKeys.MFA_SETTING_PERIOD, totpPeriod));

    return userMfaProviderConfiguration;
  }


  #region "  Private static methods  "
  private static String SetupQrCode(Site site, User user, UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    // Generate the QR code for the user
    return GenerateUserMfaQrCodeSetup
    (
      site.Name,
      user.UserName,
      GetMfaSettingValue(userMfaProviderConfiguration, MfaProvider.MfaProviderSettingKeys.MFA_SETTING_ENCRYPTED_SECRET_KEY),
      GetMfaSettingValue(userMfaProviderConfiguration, MfaProvider.MfaProviderSettingKeys.MFA_SETTING_ENCRYPTION_ALGORITHM),
      Convert.ToInt32(GetMfaSettingValue(userMfaProviderConfiguration, MfaProvider.MfaProviderSettingKeys.MFA_SETTING_DIGITS)),
      Convert.ToInt32(GetMfaSettingValue(userMfaProviderConfiguration, MfaProvider.MfaProviderSettingKeys.MFA_SETTING_PERIOD))
    );
  }

  /// <summary>
  /// Add both the issuer label prefix and issuer parameter for backward compatibility as older Google Authenticator implementations
  /// ignored the issuer paramaters while the newer versions support it according RFC2289. 
  /// Format: "otpauth://totp/{issuer}:{loginUser.UserName}?secret={loginUser.Secrets.TotpSecretKey}&issuer={issuer}&algorithm={loginUser.Secrets.TotpSecretKeyAlgorithm}&digits={loginUser.Secrets.TotpDigits}&period={loginUser.Secrets.TotpPeriod}"
  /// </summary>
  /// <param name="user"></param>
  /// <param name="oneTimePassword"></param>
  /// <returns></returns>
  private static string GenerateUserMfaQrCodeSetup(string issuer, string userName, string totpSecretKey, string totpSecretKeyEncryptionAlgorithm, int totpDigits, int totpPeriod)
  {
    // Creates url format as "otpauth://totp/{issuerName}:{userName}?secret={secret}&issuer={issuerName}" and correctly encodes the values
    QrCode qrCode = QrCode.EncodeText($"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(userName)}?secret={totpSecretKey}&issuer={Uri.EscapeDataString(issuer)}&algorithm={totpSecretKeyEncryptionAlgorithm}&digits={totpDigits}&period={totpPeriod}", QrCode.Ecc.Medium);

    return qrCode.ToSvgString(0);
  }

  private static Boolean VerifyTotp(string oneTimePassword, UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    return VerifyTOTP
    (
      oneTimePassword,
      GetMfaSettingValue(userMfaProviderConfiguration, MfaProvider.MfaProviderSettingKeys.MFA_SETTING_ENCRYPTED_SECRET_KEY),
      GetMfaSettingValue(userMfaProviderConfiguration, MfaProvider.MfaProviderSettingKeys.MFA_SETTING_ENCRYPTION_ALGORITHM),
      Convert.ToInt32(GetMfaSettingValue(userMfaProviderConfiguration, MfaProvider.MfaProviderSettingKeys.MFA_SETTING_DIGITS)),
      Convert.ToInt32(GetMfaSettingValue(userMfaProviderConfiguration, MfaProvider.MfaProviderSettingKeys.MFA_SETTING_PERIOD)),
      PREVIOUS_TIME_STEP_DELAY_DEFAULT,
      FUTURE_TIME_STEP_DELAY_DEFAULT
    );
  }

  private static Boolean VerifyTOTP(string oneTimePassword, string secretKey, string algorithm, int totpDigits, int totpPeriod, int previousTimeStepDelay, int futureTimeStepDelay)
  {
    byte[] secret = Base32Encoding.ToBytes(secretKey);

    Totp totp = new(secret, step: totpPeriod, mode: GetOtpHashMode(algorithm), totpSize: totpDigits);
    VerificationWindow window = new(previous: previousTimeStepDelay, future: futureTimeStepDelay);

#if DEBUG
    // Compute the current TOTP value
    string result = totp.ComputeTotp(); // Defaults to DateTime.UtcNow
#endif

    return totp.VerifyTotp(oneTimePassword, out long timeWindowUsed, window);
  }

  private static OtpHashMode GetOtpHashMode(string algorithm)
  {
    return algorithm
    switch
    {
      "SHA1" => OtpHashMode.Sha1,
      "SHA256" => OtpHashMode.Sha256,
      "SHA512" => OtpHashMode.Sha512,
      _ => OtpHashMode.Sha1, // Default to SHA1 if not specified
    };
  }

  private static UserMfaProviderSetting AddMfaSetting(string settingName, string settingValue)
  {
    return new UserMfaProviderSetting
    {
      SettingName = settingName,
      SettingValue = settingValue
    };
  }

  private static UserMfaProviderSetting AddMfaSetting(string settingName, int settingValue)
  {
    return AddMfaSetting(settingName, settingValue.ToString());
  }

  private static string GetMfaSettingValue(UserMfaProviderConfiguration userMfaProviderConfiguration, string settingName)
  {
    return userMfaProviderConfiguration.Settings
      .Where(setting => setting.SettingName == settingName)
      .FirstOrDefault()?.SettingValue;
  }

  private static string GetMfaSettingValue(UserMfaProviderConfiguration userMfaProviderConfiguration, string settingName, string defaultValue = "")
  {
    string value = GetMfaSettingValue(userMfaProviderConfiguration, settingName);

    return String.IsNullOrEmpty(value) ? defaultValue : value;
  }

  private static int GetMfaSettingValue(UserMfaProviderConfiguration userMfaProviderConfiguration, string settingName, int defaultValue = 0)
  {
    string value = GetMfaSettingValue(userMfaProviderConfiguration, settingName);

    return String.IsNullOrEmpty(value) ? defaultValue : Convert.ToInt32(value);
  }
  #endregion  

}
