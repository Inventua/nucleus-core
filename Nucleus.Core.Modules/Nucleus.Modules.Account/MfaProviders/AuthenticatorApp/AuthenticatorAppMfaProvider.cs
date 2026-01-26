using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Sockets;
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
  public override Task<ActionResult> BeginChallenge(Controller controller, Site site, string returnUrl, Guid sessionId)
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
    UserMfaProviderConfiguration userMfaProviderConfiguration = this.CreateUserMfaProviderConfiguration(site, user);

    return Task.FromResult(userMfaProviderConfiguration);
  }

  public override Task<ActionResult> BeginAddConfiguration(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaConfiguration)
  {
    return Task.FromResult<ActionResult>
    (
      controller.View("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/Settings.cshtml",
        new ViewModels.AuthenticatorAppUserSettings
        {
          MfaConfigurationId = (userMfaConfiguration?.Id) == null || (userMfaConfiguration?.Id) == Guid.Empty ? Guid.NewGuid() : userMfaConfiguration.Id,
          MfaProviderTypeName = this.GetType().FullName,
          QrCodeAsSvg = SetupQrCode(site, user, userMfaConfiguration) // Generated QR code as SVG
        })
    );
  }

  public override Task<ActionResult> BeginResetConfiguration(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaConfiguration)
  {
    return Task.FromResult<ActionResult>
    (
      controller.View("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/Settings.cshtml",
        new ViewModels.AuthenticatorAppUserSettings
        {
          MfaConfigurationId = userMfaConfiguration.Id,
          QrCodeAsSvg = SetupQrCode(site, user, userMfaConfiguration) // Generated QR code as SVG
        })
    );
  }

  public override Task<ActionResult> BeginCompleteConfiguration(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaConfiguration)
  {

    // TODO! work out the name of the complete form
    return Task.FromResult<ActionResult>
    (
      controller.View("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/Settings.cshtml",
        new ViewModels.AuthenticatorAppUserSettings
        {
          MfaConfigurationId = userMfaConfiguration.Id,
          IsVerified = userMfaConfiguration.Verified,
          MfaProviderTypeName = this.GetType().FullName,
          QrCodeAsSvg = SetupQrCode(site, user, userMfaConfiguration) // Generated QR code as SVG
        })
    );
  }

  public override Task<ActionResult> VerifyResponse(Controller controller, Site site, string response, UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    ViewModels.AuthenticatorAppUserSettings viewModel = new();

    if (VerifyTotp(site, response, userMfaProviderConfiguration))
    {
      viewModel.VerificationStatusMessage = "Your account was verified successfully.";
    }
    else
    {
      viewModel.VerificationStatusMessage = "The one-time password you entered is invalid. Please try again.";
    }

    return Task.FromResult<ActionResult>
    (
      controller.View("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/Settings.cshtml", viewModel)        
    );
  }

  public override Task<UserMfaProviderConfiguration> ProcessRequest(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaConfiguration, Dictionary<string, string> requestArgs)
  {
    return Task.FromResult(userMfaConfiguration);
  }

  public override Task<bool> VerifyResponse(Site site, string response, UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    throw new NotImplementedException();
  }

  public override Task<String> GetResponse(Site site, UserMfaProviderConfiguration userMfaProviderConfiguration) 
  {
    return Task.FromResult("");
  }
 
  public string SiteSettingsView() => $"~/Extensions/Account/Views/MfaProvider/_AuthenticatorAppSettings.cshtml";


  /// <summary>
  /// Creates a new UserMfaProviderConfiguration object with default settings.
  /// </summary>
  /// <param name="user"></param>
  /// <returns></returns>
  private UserMfaProviderConfiguration CreateUserMfaProviderConfiguration(Site site, User user)
  {
    UserMfaProviderConfiguration userMfaProviderConfiguration = new()
    {
      ProviderTypeName = this.GetType().FullName
    };

    // Get default settings
    string secretKey = userMfaProviderConfiguration.GetMfaSettingValue(MfaProviderSettingKeys.MFA_SETTING_ENCRYPTED_SECRET_KEY, OtpNet.Base32Encoding.ToString(System.Text.Encoding.UTF8.GetBytes(Guid.NewGuid().ToString())));
    string encryptionAlgorithm = site.GetMfaSiteSettingValue(MfaProviderSettingKeys.MFA_SETTING_ENCRYPTION_ALGORITHM, "SHA1");
    int totpDigits = userMfaProviderConfiguration.GetMfaSettingValue(MfaProviderSettingKeys.MFA_SETTING_DIGITS, 6);
    totpDigits = (totpDigits != 6 || totpDigits != 8) ? 6 : totpDigits;

    int totpPeriod = userMfaProviderConfiguration.GetMfaSettingValue(MfaProviderSettingKeys.MFA_SETTING_PERIOD, 30);
    totpPeriod = (totpPeriod != 30 || totpPeriod != 60) ? 30 : totpPeriod;

    int previousTimeStepDelay = site.GetMfaSiteSettingValue(MfaProviderSettingKeys.MFA_SETTING_PREVIOUS_TIMESTEP_DELAY , 1);
    int futureTimeStepDelay = site.GetMfaSiteSettingValue(MfaProviderSettingKeys.MFA_SETTING_FUTURE_TIMESTEP_DELAY, 1);

    // Store settings in the configuration object
    userMfaProviderConfiguration.Settings.Add(MfaProviderExtensions.AddMfaSetting(MfaProviderSettingKeys.MFA_SETTING_ENCRYPTED_SECRET_KEY, secretKey));
    userMfaProviderConfiguration.Settings.Add(MfaProviderExtensions.AddMfaSetting(MfaProviderSettingKeys.MFA_SETTING_ENCRYPTION_ALGORITHM, encryptionAlgorithm));
    userMfaProviderConfiguration.Settings.Add(MfaProviderExtensions.AddMfaSetting(MfaProviderSettingKeys.MFA_SETTING_DIGITS, totpDigits));
    userMfaProviderConfiguration.Settings.Add(MfaProviderExtensions.AddMfaSetting(MfaProviderSettingKeys.MFA_SETTING_PERIOD, totpPeriod));

    userMfaProviderConfiguration.Settings.Add(MfaProviderExtensions.AddMfaSetting(MfaProviderSettingKeys.MFA_SETTING_PREVIOUS_TIMESTEP_DELAY , previousTimeStepDelay));
    userMfaProviderConfiguration.Settings.Add(MfaProviderExtensions.AddMfaSetting(MfaProviderSettingKeys.MFA_SETTING_FUTURE_TIMESTEP_DELAY, futureTimeStepDelay));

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
      userMfaProviderConfiguration.GetMfaSettingValue(MfaProviderSettingKeys.MFA_SETTING_ENCRYPTED_SECRET_KEY),
      userMfaProviderConfiguration.GetMfaSettingValue(MfaProviderSettingKeys.MFA_SETTING_ENCRYPTION_ALGORITHM),
      Convert.ToInt32(userMfaProviderConfiguration.GetMfaSettingValue(MfaProviderSettingKeys.MFA_SETTING_DIGITS)),
      Convert.ToInt32(userMfaProviderConfiguration.GetMfaSettingValue(MfaProviderSettingKeys.MFA_SETTING_PERIOD))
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

  /// <summary>
  /// Verifies the TOTP code provided by the user.
  /// </summary>
  /// <remarks>
  /// Google Authenticator, Microsoft Authenticator, Twilio Authy is known to support only a period of 30 seconds, SHA1 algorithm, and 6 digits.
  /// </remarks>
  /// <param name="site"></param>
  /// <param name="oneTimePassword"></param>
  /// <param name="userMfaProviderConfiguration"></param>
  /// <returns></returns>
  private static Boolean VerifyTotp(Site site, string oneTimePassword, UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    // Try to verify with the stored settings
    if (!VerifyTOTP(
          oneTimePassword,
          userMfaProviderConfiguration.GetMfaSettingValue(MfaProviderSettingKeys.MFA_SETTING_ENCRYPTED_SECRET_KEY),
          userMfaProviderConfiguration.GetMfaSettingValue(MfaProviderSettingKeys.MFA_SETTING_ENCRYPTION_ALGORITHM),
          Convert.ToInt32(userMfaProviderConfiguration.GetMfaSettingValue(MfaProviderSettingKeys.MFA_SETTING_DIGITS)),
          Convert.ToInt32(userMfaProviderConfiguration.GetMfaSettingValue(MfaProviderSettingKeys.MFA_SETTING_PERIOD)),
          userMfaProviderConfiguration.GetMfaSettingValue(MfaProviderSettingKeys.MFA_SETTING_PREVIOUS_TIMESTEP_DELAY, 1),
          userMfaProviderConfiguration.GetMfaSettingValue(MfaProviderSettingKeys.MFA_SETTING_FUTURE_TIMESTEP_DELAY, 1)
        ))
    {
      // Verify failed with stored settings, try with hardcoded settings for third party apps that only support specific settings
      // Google Authenticator, Microsoft Authenticator, Twilio Authy ignore stored settings and use the settings to verify
      // algorithm to SHA1, 30 second period, 6 digits.
      // totpPeriod = 30, totpDigits = 6, algorithm = "SHA1";
      return VerifyTOTP(
          oneTimePassword,
          userMfaProviderConfiguration.GetMfaSettingValue(MfaProviderSettingKeys.MFA_SETTING_ENCRYPTED_SECRET_KEY),
          "SHA1",
          6,
          30,
          userMfaProviderConfiguration.GetMfaSettingValue(MfaProviderSettingKeys.MFA_SETTING_PREVIOUS_TIMESTEP_DELAY, 1),
          userMfaProviderConfiguration.GetMfaSettingValue(MfaProviderSettingKeys.MFA_SETTING_FUTURE_TIMESTEP_DELAY, 1)
        );
    }
    else
    {
      return true;
    }
  }


  private static Boolean VerifyTOTP(string oneTimePassword, string secretKey, string algorithm, int totpDigits, int totpPeriod, int previousTimeStepDelay, int futureTimeStepDelay)
  {
    byte[] secret = Base32Encoding.ToBytes(secretKey);

    //DateTime correctDatetime = GetCorrectDateTime();
    //TimeCorrection correction = new OtpNet.TimeCorrection(correctDatetime);

    Totp totp = new(secret, step: totpPeriod, mode: MfaProviderExtensions.GetOtpHashMode(algorithm), totpSize: totpDigits); //, timeCorrection: correction);

    VerificationWindow window = new(previous: previousTimeStepDelay, future: futureTimeStepDelay);

#if DEBUG
    // Compute the current TOTP value
    string result = totp.ComputeTotp();  // default to DateTime.UtcNow
//    string result1 = totp.ComputeTotp(correctDatetime); 
#endif

    return totp.VerifyTotp(DateTime.UtcNow, oneTimePassword, out long timeWindowUsed, window);    

    //Boolean verified1 = totp1.VerifyTotp(oneTimePassword, out long timeWindowUsed1, window);

    //return verified;
  }

  private static DateTime GetCorrectDateTime()
  {
    DateTime localDateTime;
    TcpClient client = new TcpClient("time.nist.gov", 13);

    try
    {
      using (StreamReader streamReader = new StreamReader(client.GetStream()))
      {
        string response = streamReader.ReadToEnd();
        string utcDateTimeString = response.Substring(7, 17);
        localDateTime = DateTime.ParseExact(utcDateTimeString, "yy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
      }
    }
    catch
    {
      localDateTime = DateTime.UtcNow;
    }
    finally
    {
      client.Close();
    }

    return localDateTime;
  }


  ////private static string GetSiteSetting(Site site, string settingName)
  ////{
  ////  return GetSiteSetting(site, settingName, "");
  ////}

  ////private static string GetSiteSetting(Site site, string settingName, string defaultValue = "")
  ////{
  ////  return MfaProviderExtensions.GetMfaSiteSettingValue(site, settingName, defaultValue);
  ////}

  ////private static int GetSiteSetting(Site site, string settingName, int defaultValue = 0)
  ////{
  ////  return MfaProviderExtensions.GetMfaSiteSettingValue(site, settingName, defaultValue);
  ////}

  ////private static OtpHashMode GetOtpHashMode(string algorithm)
  ////{
  ////  return algorithm
  ////  switch
  ////  {
  ////    "SHA1" => OtpHashMode.Sha1,
  ////    "SHA256" => OtpHashMode.Sha256,
  ////    "SHA512" => OtpHashMode.Sha512,
  ////    _ => OtpHashMode.Sha1, // Default to SHA1 if not specified
  ////  };
  ////}

  ////private static UserMfaProviderSetting AddMfaSetting(string settingName, string settingValue)
  ////{
  ////  return new UserMfaProviderSetting
  ////  {
  ////    SettingName = settingName,
  ////    SettingValue = settingValue
  ////  };
  ////}

  ////private static UserMfaProviderSetting AddMfaSetting(string settingName, int settingValue)
  ////{
  ////  return AddMfaSetting(settingName, settingValue.ToString());
  ////}

  ////private static string GetMfaSettingValue(UserMfaProviderConfiguration userMfaProviderConfiguration, string settingName)
  ////{
  ////  return userMfaProviderConfiguration.Settings
  ////    .Where(setting => setting.SettingName == settingName)
  ////    .FirstOrDefault()?.SettingValue;
  ////}

  ////private static string GetMfaSettingValue(UserMfaProviderConfiguration userMfaProviderConfiguration, string settingName, string defaultValue = "")
  ////{
  ////  string value = GetMfaSettingValue(userMfaProviderConfiguration, settingName);

  ////  return String.IsNullOrEmpty(value) ? defaultValue : value;
  ////}

  ////private static int GetMfaSettingValue(UserMfaProviderConfiguration userMfaProviderConfiguration, string settingName, int defaultValue = 0)
  ////{
  ////  string value = GetMfaSettingValue(userMfaProviderConfiguration, settingName);

  ////  return String.IsNullOrEmpty(value) ? defaultValue : Convert.ToInt32(value);
  ////}
  #endregion

}
