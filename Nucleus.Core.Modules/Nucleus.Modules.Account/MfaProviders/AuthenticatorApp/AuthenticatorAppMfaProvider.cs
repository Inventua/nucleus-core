using Microsoft.AspNetCore.Mvc;
using Net.Codecrete.QrCodeGenerator;
using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Models;
using Nucleus.Modules.Account.MfaProviders.AuthenticatorApp.Models;
using OtpNet;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Nucleus.Modules.Account.MfaProviders.AuthenticatorApp;

[DisplayName("Authenticator App")]
[Description("Multi-factor authentication provider offering an extra layer of security.")]
public class AuthenticatorAppMfaProvider : IMfaProvider
{
  private SiteSettings GetSiteSettings(Site site)
  {
    SiteSettings siteSettings = new();
    siteSettings.GetSettings(site);
    return siteSettings;
  }

  public Task<MfaProviderSiteSettingsBase> CreateSiteSettings()
  {
    return Task.FromResult<MfaProviderSiteSettingsBase>(new SiteSettings());
  }

  public Task<MfaProviderUserSettingsBase> CreateUserSettings()
  {
    return Task.FromResult<MfaProviderUserSettingsBase>(new UserSettings());
  }

  public Task<ActionResult> BeginChallenge(Controller controller, Site site, User user, Guid sessionId, UserMfaProviderConfiguration userMfaConfiguration, string returnUrl)
  {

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

  public Task<UserMfaProviderConfiguration> CreateConfiguration(Site site, User user)
  {
    UserMfaProviderConfiguration userMfaProviderConfiguration = this.CreateUserMfaProviderConfiguration(site, user);

    return Task.FromResult(userMfaProviderConfiguration);
  }

  public Task<ActionResult> BeginAddConfiguration(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaConfiguration)
  {
    return Task.FromResult<ActionResult>
    (
      controller.View("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/UserSettings.cshtml",
        new ViewModels.AuthenticatorAppUserSettings
        {
          MfaConfigurationId = (userMfaConfiguration?.Id) == null || (userMfaConfiguration?.Id) == Guid.Empty ? Guid.NewGuid() : userMfaConfiguration.Id,
          MfaProviderTypeName = this.GetType().FullName,
          VerificationCodeLength = GetSiteSettings(site).Digits,
          QrCodeAsSvg = SetupQrCode(site, user, userMfaConfiguration), // Generated QR code as SVG
          SecretKey = GetUserSettings(user, userMfaConfiguration).GetSecretKey(site)
        })
    );
  }

  public Task<ActionResult> BeginResetConfiguration(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaConfiguration)
  {
    return Task.FromResult<ActionResult>
    (
      controller.View("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/UserSettings.cshtml",
        new ViewModels.AuthenticatorAppUserSettings
        {
          MfaConfigurationId = userMfaConfiguration.Id,
          VerificationCodeLength = GetSiteSettings(site).Digits,
          QrCodeAsSvg = SetupQrCode(site, user, userMfaConfiguration), // Generated QR code as SVG
          SecretKey = GetUserSettings(user, userMfaConfiguration).GetSecretKey(site)
        })
    );
  }

  public Task<ActionResult> BeginCompleteConfiguration(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaConfiguration)
  {

    // TODO! work out the name of the complete form
    return Task.FromResult<ActionResult>
    (
      controller.View("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/UserSettings.cshtml",
        new ViewModels.AuthenticatorAppUserSettings
        {
          MfaConfigurationId = userMfaConfiguration.Id,
          IsVerified = userMfaConfiguration.Verified,
          VerificationCodeLength = GetSiteSettings(site).Digits,
          MfaProviderTypeName = this.GetType().FullName,
          QrCodeAsSvg = SetupQrCode(site, user, userMfaConfiguration), // Generated QR code as SVG
          SecretKey = GetUserSettings(user, userMfaConfiguration).GetSecretKey(site)
        })
    );
  }

  public Task<ActionResult> VerifyResponse(Controller controller, Site site, string response, UserMfaProviderConfiguration userMfaProviderConfiguration)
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

  public Task<UserMfaProviderConfiguration> ProcessRequest(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaConfiguration, Dictionary<string, string> requestArgs)
  {
    return Task.FromResult(userMfaConfiguration);
  }

  public Task<bool> VerifyResponse(Site site, string response, UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    throw new NotImplementedException();
  }

  public Task<String> GetResponse(Site site, UserMfaProviderConfiguration userMfaProviderConfiguration) 
  {
    return Task.FromResult("");
  }
 
  public string SiteSettingsView() => $"~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/SiteSettings.cshtml";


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

    UserSettings settings = new();
    settings.GetSettings(userMfaProviderConfiguration);        
    settings.SetSecretKey (site, OtpNet.Base32Encoding.ToString(System.Text.Encoding.UTF8.GetBytes(GenerateToken(12))));
    settings.SetSettings(userMfaProviderConfiguration);

    return userMfaProviderConfiguration;
  }

  private static readonly char[] chars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890".ToCharArray();

  /// <summary>
  /// Generate a random string token.
  /// </summary>
  /// <param name="size"></param>
  /// <returns></returns>
  private static string GenerateToken(int size)
  {
    byte[] data = new byte[4 * size];
    using (RandomNumberGenerator generator = RandomNumberGenerator.Create())
    {
      generator.GetBytes(data);
    }

    StringBuilder result = new(size);
    for (int index = 0; index < size; index++)
    {
      var rnd = BitConverter.ToUInt32(data, index * 4);
      var idx = rnd % chars.Length;

      result.Append(chars[idx]);
    }

    return result.ToString();
  }


  private static UserSettings GetUserSettings(User user, UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    UserSettings settings = new();
    settings.GetSettings(userMfaProviderConfiguration);
    return settings;
  }

  private static String SetupQrCode(Site site, User user, UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    UserSettings settings = new();
    settings.GetSettings(userMfaProviderConfiguration);

    // Generate the QR code for the user
    return GenerateUserMfaQrCodeSetup
    (
      site.Name,
      user.UserName,
      settings.EncryptedSecretKey,
      settings.Algorithm,
      settings.Digits,
      settings.Period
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
  private static string GenerateUserMfaQrCodeSetup(string issuer, string userName, string totpSecretKey, OtpHashMode totpSecretKeyEncryptionAlgorithm, int totpDigits, int totpPeriod)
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
    UserSettings settings = new();
    settings.GetSettings(userMfaProviderConfiguration);

    // Try to verify with the stored settings
    if (!VerifyTOTP
    (
      oneTimePassword,
      settings.EncryptedSecretKey,
      settings.Algorithm,
      settings.Digits,
      settings.Period,
      settings.PreviousTimeStepDelay,
      settings.FutureTimeStepDelay          
    ))
    {
      // Verify failed with stored settings, try with hardcoded settings for third party apps that only support specific settings
      // Google Authenticator, Microsoft Authenticator, Twilio Authy ignore stored settings and use the settings to verify
      // algorithm to SHA1, 30 second period, 6 digits.
      // totpPeriod = 30, totpDigits = 6, algorithm = "SHA1";
      return VerifyTOTP
      (
        oneTimePassword,
        settings.EncryptedSecretKey,
        OtpHashMode.Sha1,
        6,
        30,
        settings.PreviousTimeStepDelay,
        settings.FutureTimeStepDelay
      );
    }
    else
    {
      return true;
    }
  }


  private static Boolean VerifyTOTP(string oneTimePassword, string secretKey, OtpHashMode algorithm, int totpDigits, int totpPeriod, int previousTimeStepDelay, int futureTimeStepDelay)
  {
    byte[] secret = Base32Encoding.ToBytes(secretKey);

    //DateTime correctDatetime = GetCorrectDateTime();
    //TimeCorrection correction = new OtpNet.TimeCorrection(correctDatetime);

    Totp totp = new(secret, step: totpPeriod, mode: algorithm, totpSize: totpDigits); //, timeCorrection: correction);

    VerificationWindow window = new(previous: previousTimeStepDelay, future: futureTimeStepDelay);

#if DEBUG
    // Compute the current TOTP value
    string result = totp.ComputeTotp();  // default to DateTime.UtcNow
//    string result1 = totp.ComputeTotp(correctDatetime); 
#endif

    return totp.VerifyTotp(DateTime.UtcNow, oneTimePassword, out long timeWindowUsed, window);    

  }


}
