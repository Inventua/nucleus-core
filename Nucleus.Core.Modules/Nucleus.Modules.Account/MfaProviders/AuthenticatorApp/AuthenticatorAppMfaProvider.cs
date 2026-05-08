using Net.Codecrete.QrCodeGenerator;
using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Modules.Account.MfaProviders.AuthenticatorApp.Models;
using OtpNet;
using System;
using System.ComponentModel;
using System.Text;
using System.Threading.Tasks;

namespace Nucleus.Modules.Account.MfaProviders.AuthenticatorApp;

[DisplayName("Authenticator App")]
[Description("The Authenticator App multi-factor authentication provider uses an Authenticator app on your mobile device and the TOTP (RFC 6238) algorithm to generate a time-based one-time password.")]
public class AuthenticatorAppMfaProvider : IMfaProvider
{
  private const int SECRET_TOKEN_LENGTH = 15;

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

  public async Task<MfaProviderUserSettings> SetUserSettings(Site site, User user, MfaProviderView viewModel, UserMfaProviderConfiguration config)
  {
    // pull settings from config
    //UserSettings userSettings = (UserSettings)await this.GetUserSettings(config);
    UserSettings userSettings = await GetEffectiveSettings(site, config);

    // read provider-specific settings from the viewModel into userSettings
    ViewModels.AuthenticatorAppUserSettings userSettingsViewModel = viewModel as ViewModels.AuthenticatorAppUserSettings;

    if (!String.IsNullOrEmpty(userSettingsViewModel.SecretKey))
    {
      userSettings.SetSecretKey(site, userSettingsViewModel.SecretKey);
    }       

    // push settings to config
    userSettings.SetSettings(config);
   
    return userSettings;
  }

  public async Task<MfaProviderChallenge> BeginChallenge(Site site, User user, Guid sessionId, UserMfaProviderConfiguration config, string returnUrl)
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

      VerificationCodeLength = userSettings.Digits,
      SessionId = sessionId,
      ReturnUrl = returnUrl
    };
  }

  public async Task<MfaProviderUserSettings> CreateUserConfiguration(Site site, User user)
  {
    UserSettings userSettings = new();

    // we must generate a secret key before the Authenticator App config is created(saved) because the QR code and app registration process
    // requires the secret key. 
    userSettings.SetSecretKey(site, Encryption.GenerateToken(SECRET_TOKEN_LENGTH));

    SiteSettings siteSettings = (SiteSettings)await this.GetSiteSettings(site);

    // This is a new setup, use site settings
    userSettings.PreviousTimeStepDelay = siteSettings.PreviousTimeStepDelay;
    userSettings.FutureTimeStepDelay = siteSettings.FutureTimeStepDelay;
    userSettings.Algorithm = siteSettings.Algorithm;
    userSettings.Digits = siteSettings.Digits;
    userSettings.Period = siteSettings.Period;

    return userSettings;
  }

  public async Task<MfaProviderView> BeginAddUserConfiguration(Site site, User user, UserMfaProviderConfiguration config)
  {
    return await BuildViewModel("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/UserSettings.cshtml", site, user, config, null);
  }

  public async Task<MfaProviderView> BeginResetUserConfiguration(Site site, User user, UserMfaProviderConfiguration config)
  {

    UserSettings userSettings = (UserSettings)await this.GetUserSettings(config);

    // reset secret key 
    userSettings.SetSecretKey(site, Encryption.GenerateToken(SECRET_TOKEN_LENGTH));

    SiteSettings siteSettings = (SiteSettings)await this.GetSiteSettings(site);

    // use site settings
    userSettings.PreviousTimeStepDelay = siteSettings.PreviousTimeStepDelay;
    userSettings.FutureTimeStepDelay = siteSettings.FutureTimeStepDelay;
    userSettings.Algorithm = siteSettings.Algorithm;
    userSettings.Digits = siteSettings.Digits;
    userSettings.Period = siteSettings.Period;

    userSettings.SetSettings(config);

    return await BuildViewModel("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/UserSettings.cshtml", site, user, config, null);   
  }

  public async Task<MfaProviderView> BeginEditUserConfiguration(Site site, User user, UserMfaProviderConfiguration config)
  {
    return await BuildViewModel("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/UserSettings.cshtml", site, user, config, null);
  }

  public async Task<MfaProviderView> VerifyConfigurationResponse(Site site, User user, MfaProviderView response, UserMfaProviderConfiguration config)
  {
    UserSettings userSettings = await GetEffectiveSettings(site, config);
    
    ViewModels.AuthenticatorAppUserSettings viewModel = response as ViewModels.AuthenticatorAppUserSettings;
    string message;
    

    if (VerifyTotp(site, response.ChallengeResponse, userSettings))
    {
      message = "Your account was verified successfully.";
      config.Verified = true;
    }
    else
    {
      message = "The one-time password you entered is invalid.";
      config.Verified = false;
    }

    return await BuildViewModel("~/Extensions/Account/MfaProviders/AuthenticatorApp/Views/UserSettings.cshtml", site, user, config, message);
  }

  public async Task<Boolean> VerifyChallengeResponse(Site site, User user, MfaProviderChallenge response, UserMfaProviderConfiguration config)
  {
    UserSettings userSettings = await GetEffectiveSettings(site, config);

    if (VerifyTotp(site, response.ChallengeResponse, userSettings))
    {
      return true;
    }
    else
    {
      response.Message = "The one-time password you entered is invalid.";
      return false;
    }
  }

  public async Task<Boolean> SendChallengeData(Site site, User user, UserMfaProviderConfiguration config)
  {
    return false;
  }

  private async Task<ViewModels.AuthenticatorAppUserSettings> BuildViewModel(string viewName, Site site, User user, UserMfaProviderConfiguration config, string message)
  {
    UserSettings userSettings = await GetEffectiveSettings(site, config);
    return new ViewModels.AuthenticatorAppUserSettings
    {
      ViewName = viewName,

      ConfigurationId = config.Id,
      ConfigurationName = config.Name,
      ProviderTypeName = this.GetType().ShortTypeName(),
      ProviderUserSettings = userSettings,
      ProviderUserSettingsTypeName = userSettings?.GetType().ShortTypeName(),

      Verified = config.Verified,
      Message = message,  

      VerificationCodeLength = ((UserSettings)userSettings).Digits,
      QrCodeAsSvg = SetupQrCode(site, user, (UserSettings)userSettings), // Generated QR code as SVG
      SecretKey = ((UserSettings)userSettings).GetSecretKey(site)
    };
  }


  ////private static UserSettings GetUserSettings(User user, UserMfaProviderConfiguration userMfaProviderConfiguration)
  ////{
  ////  UserSettings settings = new();
  ////  settings.GetSettings(userMfaProviderConfiguration);
  ////  return settings;
  ////}

  private async Task<UserSettings> GetEffectiveSettings(Site site, UserMfaProviderConfiguration config)
  {
    UserSettings userSettings = (UserSettings)await GetUserSettings(config);

    if (!config.Verified)
    {
      SiteSettings siteSettings = (SiteSettings)await this.GetSiteSettings(site);

      // This is a new setup, use site settings
      userSettings.PreviousTimeStepDelay = siteSettings.PreviousTimeStepDelay;
      userSettings.FutureTimeStepDelay = siteSettings.FutureTimeStepDelay;
      userSettings.Algorithm = siteSettings.Algorithm;
      userSettings.Digits = siteSettings.Digits;
      userSettings.Period = siteSettings.Period;
    }

    return userSettings;
  }

  private static String SetupQrCode(Site site, User user, UserSettings settings)
  {   
    // Generate the QR code for the user
    return GenerateUserMfaQrCodeSetup
    (
      site.Name,
      user.UserName,
      settings.GetSecretKey(site),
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
    // Creates an url in the format: "otpauth://totp/{issuerName}:{userName}?secret={secret}&issuer={issuerName}"
    // wuth url-escaped values
    string encodedSecret = OtpNet.Base32Encoding.ToString(System.Text.Encoding.UTF8.GetBytes(totpSecretKey));
    QrCode qrCode = QrCode.EncodeText($"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(userName)}?secret={encodedSecret}&issuer={Uri.EscapeDataString(issuer)}&algorithm={totpSecretKeyEncryptionAlgorithm}&digits={totpDigits}&period={totpPeriod}", QrCode.Ecc.Medium);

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
    if (!Totp.VerifyTOTP
    (
      oneTimePassword,
      settings.GetSecretKey(site),
      settings.Algorithm,
      settings.Digits,
      settings.Period,
      settings.PreviousTimeStepDelay,
      settings.FutureTimeStepDelay          
    ))
    {
      // If verification fails with stored settings, try with hardcoded settings for third party apps that only support specific settings
      // Google Authenticator, Microsoft Authenticator, Twilio Authy ignore stored settings and use the settings to verify
      // algorithm to SHA1, 30 second period, 6 digits.
      // totpPeriod = 30, totpDigits = 6, algorithm = "SHA1";
      return Totp.VerifyTOTP
      (
        oneTimePassword,
        settings.GetSecretKey(site),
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
}
