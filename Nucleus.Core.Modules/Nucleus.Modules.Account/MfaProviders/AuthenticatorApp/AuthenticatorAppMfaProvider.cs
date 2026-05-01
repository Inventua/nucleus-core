using Microsoft.AspNetCore.Mvc;
using Net.Codecrete.QrCodeGenerator;
using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Modules.Account.MfaProviders.AuthenticatorApp.ViewModels;
using Nucleus.Modules.Account.MfaProviders.AuthenticatorApp.Models;
using OtpNet;
using System;
using System.ComponentModel;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Nucleus.Modules.Account.MfaProviders.AuthenticatorApp;

[DisplayName("Authenticator App")]
[Description("Multi-factor authentication provider offering an extra layer of security.")]
public class AuthenticatorAppMfaProvider : IMfaProvider
{
  public string SiteSettingsView() => $"~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/SiteSettings.cshtml";

  public Task<MfaProviderSiteSettings> GetSiteSettings(Site site)
  {
    SiteSettings siteSettings = new();
    siteSettings.GetSettings(site);
    return Task.FromResult<MfaProviderSiteSettings>(siteSettings);
  }

  public Task<MfaProviderUserSettings> GetUserSettings(UserMfaProviderConfiguration userMfaConfiguration)
  {
    UserSettings settings = new();
    settings.GetSettings(userMfaConfiguration);
    return Task.FromResult<MfaProviderUserSettings>(settings);
  }

  public async Task<MfaProviderView> BeginChallenge(Site site, User user, Guid sessionId, UserMfaProviderConfiguration config, string returnUrl)
  {
    UserSettings userSettings = (UserSettings)await GetUserSettings(config);

    return new ViewModels.AuthenticatorAppChallenge
    {
      ViewName = "~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/Challenge.cshtml",
      ConfigurationId = config.Id,
      ConfigurationName = config.Name,
      ProviderTypeName = this.GetType().ShortTypeName(),
      ProviderUserSettings = userSettings,
      ProviderUserSettingsTypeName = userSettings?.GetType().ShortTypeName(),

      SessionId = sessionId,
      ReturnUrl = returnUrl
    };

    //return Task.FromResult<ActionResult>
    //(
    //  controller.View("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/Challenge.cshtml",
    //    new ViewModels.AuthenticatorAppChallenge
    //    {
    //      SessionId = sessionId,
    //      ReturnUrl = returnUrl, 
    //      ProviderTypeName = this.GetType().ShortTypeName(), 
    //      ProviderUserSettings = userSettings,
    //      ProviderUserSettingsTypeName = userSettings?.GetType().ShortTypeName()
    //    })
    //);
  }

  public Task<MfaProviderUserSettings> CreateUserConfiguration(Site site, User user)
  {

    //UserMfaProviderConfiguration userMfaProviderConfiguration = new()
    //{
    //  ProviderTypeName = this.GetType().ShortTypeName()
    //};

    UserSettings settings = new();
    
   // settings.GetSettings(userMfaProviderConfiguration);
    settings.SetSecretKey(site, OtpNet.Base32Encoding.ToString(System.Text.Encoding.UTF8.GetBytes(GenerateToken(12))));
    //settings.SetSettings(userMfaProviderConfiguration);

    return Task.FromResult((MfaProviderUserSettings)settings);
  }

  public async Task<MfaProviderView> BeginAddUserConfiguration(Site site, User user, UserMfaProviderConfiguration config)
  {
    //SiteSettings siteSettings = (SiteSettings) await this.GetSiteSettings(site);
    //(userMfaConfiguration?.Id) == null || (userMfaConfiguration?.Id) == Guid.Empty ? Guid.NewGuid() : userMfaConfiguration.Id

    return await BuildViewModel("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/UserSettings.cshtml", site, user, config);

    //return 
    //(
    //  controller.View
    //  (
    //    "~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/UserSettings.cshtml",
    //    await BuildViewModel(site, user, userSettings)
    //  )
    //);
  }

  public async Task<MfaProviderView> BeginResetUserConfiguration(Site site, User user, UserMfaProviderConfiguration config)
  {
    return await BuildViewModel("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/UserSettings.cshtml", site, user, config);
    //SiteSettings siteSettings = (SiteSettings)await this.GetSiteSettings(site);

    //return 
    //(
    //  controller.View
    //  (
    //    "~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/UserSettings.cshtml",
    //    await BuildViewModel(site, user, config)
    //  )
    //);
  }

  public async Task<MfaProviderView> BeginEditUserConfiguration(Site site, User user, UserMfaProviderConfiguration config)
  {
    return await BuildViewModel("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/UserSettings.cshtml", site, user, config);
    //// TODO! work out the name of the complete form
    //return 
    //(
    //  controller.View
    //  (
    //    "~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/UserSettings.cshtml",
    //    await BuildViewModel(site, user, userSettings)
    //  )
    //);
  }

  public async Task<MfaProviderView> VerifyResponse(Site site, User user, MfaProviderView response, UserMfaProviderConfiguration config)
  {
    UserSettings userSettings = (UserSettings) await this.GetUserSettings(config);
    ViewModels.AuthenticatorAppUserSettings viewModel = new();

    if (VerifyTotp(site, ((AuthenticatorAppChallenge)response).OneTimePassword, userSettings))
    {
      viewModel.VerificationStatusMessage = "Your account was verified successfully.";
    }
    else
    {
      viewModel.VerificationStatusMessage = "The one-time password you entered is invalid. Please try again.";
    }

    return await BuildViewModel("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/UserSettings.cshtml", site, user, config);

    //return Task.FromResult<ActionResult>
    //(
    //  controller.View("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/Settings.cshtml", viewModel)        
    //);
  }

  public async Task<Boolean> SendChallenge(Site site, User user, UserMfaProviderConfiguration config)
  {
    UserSettings userSettings =(UserSettings) await this.GetUserSettings(config);
    return false;
  }

  //public Task<bool> VerifyResponse(Site site, string response, MfaProviderUserSettings userSettings)
  //{
  //  throw new NotImplementedException();
  //}

  public Task<String> GetResponse(Site site, MfaProviderUserSettings userSettings) 
  {
    return Task.FromResult("");
  }


  private async Task<ViewModels.AuthenticatorAppUserSettings> BuildViewModel(string viewName, Site site, User user, UserMfaProviderConfiguration config)
  {
    SiteSettings siteSettings = (SiteSettings)await this.GetSiteSettings(site);
    UserSettings userSettings = GetUserSettings(user, config);

    return new ViewModels.AuthenticatorAppUserSettings
    {
      ViewName = viewName,

      ConfigurationId = config.Id,
      ConfigurationName = config.Name,
      ProviderTypeName = this.GetType().ShortTypeName(),
      ProviderUserSettings = userSettings,
      ProviderUserSettingsTypeName = userSettings?.GetType().ShortTypeName(),

      VerificationCodeLength = siteSettings.Digits,
      QrCodeAsSvg = SetupQrCode(site, user, (UserSettings)userSettings), // Generated QR code as SVG
      SecretKey = ((UserSettings)userSettings).GetSecretKey(site)
    };
  }


  ///// <summary>
  ///// Creates a new UserMfaProviderConfiguration object with default settings.
  ///// </summary>
  ///// <param name="user"></param>
  ///// <returns></returns>
  //private UserMfaProviderConfiguration CreateUserMfaProviderConfiguration(Site site, User user)
  //{
  //  UserMfaProviderConfiguration userMfaProviderConfiguration = new()
  //  {
  //    ProviderTypeName = this.GetType().ShortTypeName()
  //  };

  //  UserSettings settings = new();
  //  settings.GetSettings(userMfaProviderConfiguration);        
  //  settings.SetSecretKey (site, OtpNet.Base32Encoding.ToString(System.Text.Encoding.UTF8.GetBytes(GenerateToken(12))));
  //  settings.SetSettings(userMfaProviderConfiguration);

  //  return userMfaProviderConfiguration;
  //}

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

  private static String SetupQrCode(Site site, User user, UserSettings settings)
  {   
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
  private static Boolean VerifyTotp(Site site, string oneTimePassword, MfaProviderUserSettings userSettings)
  {
    UserSettings settings = (UserSettings)userSettings;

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
