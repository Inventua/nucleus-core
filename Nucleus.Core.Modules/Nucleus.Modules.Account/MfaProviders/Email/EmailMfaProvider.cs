using Microsoft.Extensions.Logging;
using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Mail;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Mail;
using Nucleus.Extensions;
using Nucleus.Modules.Account.MfaProviders.Email.Models;
using Nucleus.Modules.Account.MfaProviders.Email.ViewModels;
using System;
using System.ComponentModel;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Nucleus.Modules.Account.MfaProviders.Email;

[DisplayName("Email Verification")]
[Description("The email multi-factor authentication provider sends a one-time password (OTP) to the user's email address.")]
public class EmailMfaProvider : IMfaProvider
{
  private const int SECRET_TOKEN_LENGTH = 32;

  private IMailTemplateManager MailTemplateManager { get; }

  private IMailClientFactory MailClientFactory { get; }
 
  private IPageManager PageManager { get; }

  private ILogger Logger { get; }

  public EmailMfaProvider(IMailTemplateManager mailTemplateManager, IMailClientFactory mailClientFactory, IPageManager pageManager, ILogger<EmailMfaProvider> logger)
  {
    this.MailTemplateManager = mailTemplateManager;
    this.MailClientFactory = mailClientFactory;
    this.PageManager = pageManager;

    this.Logger = logger;
  }

  public string SiteSettingsView() => $"~/Extensions/Account/MfaProviders/Email/Views/SiteSettings.cshtml";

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

  public async Task<MfaProviderUserSettings> SetUserSettings(Site site, User user, MfaProviderView viewModel, UserMfaProviderConfiguration userMfaConfiguration)
  {
    UserSettings settings = await this.GetEffectiveSettings(site, userMfaConfiguration);

    ViewModels.EmailSettings userSettingsViewModel = viewModel as ViewModels.EmailSettings;

    if (!String.IsNullOrEmpty(userSettingsViewModel.SecretKey))
    {
      settings.SetSecretKey(site, userSettingsViewModel.SecretKey);
    }

    if (!String.IsNullOrEmpty(userSettingsViewModel.EmailAddress))
    {
      settings.EmailAddress = userSettingsViewModel.EmailAddress;
    }

    settings.SetSettings(userMfaConfiguration);

    return settings;
  }

  public async Task<MfaProviderUserSettings> CreateUserConfiguration(Site site, User user)
  {
    UserSettings userSettings = new();

    // we  generate a secret key before the Email App config is created(saved) to be consistent with the Authenticator app provider. 
    userSettings.SetSecretKey(site, Encryption.GenerateToken(SECRET_TOKEN_LENGTH));

    SiteSettings siteSettings = (SiteSettings)await this.GetSiteSettings(site);

    // This is a new setup, use site settings
    userSettings.PreviousTimeStepDelay = siteSettings.PreviousTimeStepDelay;
    userSettings.FutureTimeStepDelay = siteSettings.FutureTimeStepDelay;
    userSettings.Algorithm = siteSettings.Algorithm;
    userSettings.Digits = siteSettings.Digits;
    userSettings.Period = siteSettings.Period;

    // default to email from user profile
    userSettings.EmailAddress = user.Profile.GetProperty(System.Security.Claims.ClaimTypes.Email)?.Value;

    return userSettings;
  }

  public async Task<MfaProviderView> BeginAddUserConfiguration(Site site, User user, UserMfaProviderConfiguration config)
  {
    EmailSettings viewModel = await BuildViewModel("~/Extensions/Account/MfaProviders/Email/Views/UserSettings.cshtml", site, user, config, null);
    UserSettings settings = (UserSettings) await this.GetUserSettings(config);

    viewModel.SecretKey = settings.GetSecretKey(site);

    return viewModel;
  }

  public async Task<MfaProviderView> BeginEditUserConfiguration(Site site, User user, UserMfaProviderConfiguration config)
  {
    return await BuildViewModel("~/Extensions/Account/MfaProviders/Email/Views/UserSettings.cshtml", site, user, config, null);
  }

  public async Task<MfaProviderView> BeginResetUserConfiguration(Site site, User user, UserMfaProviderConfiguration config)
  {
    UserSettings userSettings = (UserSettings) await this.GetUserSettings(config);

    // reset secret key 
    userSettings.SetSecretKey(site, Encryption.GenerateToken(SECRET_TOKEN_LENGTH));

    SiteSettings siteSettings = (SiteSettings)await this.GetSiteSettings(site);

    // use site settings
    userSettings.PreviousTimeStepDelay = siteSettings.PreviousTimeStepDelay;
    userSettings.FutureTimeStepDelay = siteSettings.FutureTimeStepDelay;
    userSettings.Algorithm = siteSettings.Algorithm;
    userSettings.Digits = siteSettings.Digits;
    userSettings.Period = siteSettings.Period;

    // clear email 
    userSettings.EmailAddress = user.Profile.GetProperty(System.Security.Claims.ClaimTypes.Email)?.Value;

    userSettings.SetSettings(config);

    return await BuildViewModel("~/Extensions/Account/MfaProviders/Email/Views/UserSettings.cshtml", site, user, config, null);
  }

  public async Task<MfaProviderChallenge> BeginChallenge(Site site, User user, Guid sessionId, UserMfaProviderConfiguration config, string returnUrl)
  {
    UserSettings userSettings = (UserSettings)await this.GetUserSettings(config);
    
    // Send OTP code to email
    await this.SendMail(site, user, userSettings);

    return new EmailChallenge
    {
      ViewName = "~/Extensions/Account/MfaProviders/Email/Views/Challenge.cshtml",

      ConfigurationId = config.Id,
      ConfigurationName = config.Name,
      ProviderTypeName = this.GetType().ShortTypeName(),
      ProviderUserSettings = userSettings,
      ProviderUserSettingsTypeName = userSettings?.GetType().ShortTypeName(),
      ObfuscatedEmail = ObfuscateEmail(userSettings.EmailAddress),
      VerificationCodeLength = userSettings.Digits,

      SessionId = sessionId,
      ReturnUrl = returnUrl
    };
  }

  public async Task<MfaProviderView> VerifyConfigurationResponse(Site site, User user, MfaProviderView response, UserMfaProviderConfiguration config)
  {
    string message;
    UserSettings userSettings = await GetEffectiveSettings(site, config);

    if (VerifyTotp(site, response.ChallengeResponse, userSettings))
    {
      message = "Your account was verified successfully.";
      config.Verified = true;
    }
    else
    {
      message = "The one-time password you entered is invalid. Please try again.";
      config.Verified = false;
    }

    return await BuildViewModel("~/Extensions/Account/MfaProviders/Email/Views/UserSettings.cshtml", site, user, config, message);

    //////return new EmailSettings
    //////{
    //////  ViewName = "~/Extensions/Account/MfaProviders/Email/Views/UserSettings.cshtml",

    //////  ConfigurationId = config.Id,
    //////  ConfigurationName = config.Name,

    //////  ProviderTypeName = this.GetType().ShortTypeName(),
    //////  ProviderUserSettings = userSettings,
    //////  ProviderUserSettingsTypeName = userSettings?.GetType().ShortTypeName(),
    //////  MfaProviderViewTypeName = typeof(EmailChallenge).ShortTypeName(),
            
    //////  Verified = config.Verified,
    //////  Message = message,

    //////  VerificationStatusMessage = message
    //////};
  }

  public async Task<Boolean> VerifyChallengeResponse(Site site, User user, MfaProviderChallenge response, UserMfaProviderConfiguration config)
  {
    UserSettings userSettings = await GetEffectiveSettings(site, config);

    return VerifyTotp(site, response.ChallengeResponse, userSettings);
  }

  public async Task<Boolean> SendChallengeData(Site site, User user, UserMfaProviderConfiguration config)
  {
    UserSettings userSettings = await GetEffectiveSettings(site, config);

    await SendMail(site, user, userSettings);

    return true;
  }

  private async Task<UserSettings> GetEffectiveSettings(Site site, UserMfaProviderConfiguration config)
  {
    UserSettings userSettings = (UserSettings) await this.GetUserSettings(config);
    SiteSettings siteSettings = (SiteSettings) await this.GetSiteSettings(site);

    if (!config.Verified)
    {
      // This is a new setup, use site settings
      userSettings.PreviousTimeStepDelay = siteSettings.PreviousTimeStepDelay;
      userSettings.FutureTimeStepDelay = siteSettings.FutureTimeStepDelay;
      userSettings.Algorithm = siteSettings.Algorithm;
      userSettings.Digits = siteSettings.Digits;
      userSettings.Period = siteSettings.Period;
    }

    return userSettings;
  }

  private async Task<ViewModels.EmailSettings> BuildViewModel(string viewName, Site site, User user, UserMfaProviderConfiguration config, string message)
  {
    UserSettings userSettings = await GetEffectiveSettings(site, config);

    return new ViewModels.EmailSettings
    {
      ViewName = viewName,

      ConfigurationId = config.Id,
      ConfigurationName = config.Name,
      ProviderTypeName = this.GetType().ShortTypeName(),
      ProviderUserSettings = userSettings,
      ProviderUserSettingsTypeName = userSettings.GetType().ShortTypeName(),

      Verified = config.Verified,
      Message = message,
      VerificationCodeLength = userSettings.Digits,
      EmailAddress = userSettings.EmailAddress,
      SecretKey = userSettings.GetSecretKey(site)
    };
  }
  
  private async Task SendMail(Site site, User user, UserSettings settings)
  {      
    SiteSettings siteSettings = (SiteSettings)await this.GetSiteSettings(site);
    SitePages sitePages = site.GetSitePages();

    string responseCode = Totp.GetTotp
    (
      settings.GetSecretKey(site),
      settings.Algorithm,
      settings.Digits,
      settings.Period,
      settings.PreviousTimeStepDelay,
      settings.FutureTimeStepDelay
    );

    using (IMailClient client = this.MailClientFactory.Create(site))
    {
      try
      {
        MailTemplateData mailTemplateData = new MailTemplateData
        {
          Site = site,
          User = user.GetCensored(),
          LoginPage = sitePages.LoginPageId.HasValue ? await this.PageManager.Get(sitePages.LoginPageId.Value) : null,
          PrivacyPage = sitePages.PrivacyPageId.HasValue ? await this.PageManager.Get(sitePages.PrivacyPageId.Value) : null,
          TermsPage = sitePages.TermsPageId.HasValue ? await this.PageManager.Get(sitePages.TermsPageId.Value) : null,

          OneTimePassword = responseCode
        };

        MailTemplate template = await this.MailTemplateManager.Get(siteSettings.MailTemplateId);
        if (template == null)
        {
          // generate default template
          template = new Abstractions.Models.Mail.MailTemplate()
          {
            Subject = $"Your multi-factor sign in code to @Model.Site.Name ",
            Body = 
              "@Model.User.UserName," +
              "<p>You are receiving this email because you have configured multi-factor authentication using this address at <a href=\"@Model.Site.AbsoluteUrl(true)\">@Model.Site.Name</a>, and a sign-in is in progrress.</p>" +
              "<p>Your sign in code is <strong>@Model.OneTimePassword</strong></p>" +
              "Use this one-time password to complete your sign in. If this wasn't you, please change your password."
          };
        }

        await client.Send(template, mailTemplateData, settings.EmailAddress);
      }
      catch (Exception ex)
      {
        this.Logger.LogError(ex, "Error sending multi-factor authentication email.");
        throw;
      }
    }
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
  private static Boolean VerifyTotp(Site site, string oneTimePassword, UserSettings settings)
  {
    return Totp.VerifyTOTP
    (
      oneTimePassword,
      settings.GetSecretKey(site),
      settings.Algorithm,
      settings.Digits,
      settings.Period,
      settings.PreviousTimeStepDelay,
      settings.FutureTimeStepDelay
    );
  }

  private static string ObfuscateEmail(string email)
  {
    const string _MASK_PATTERN = @"(?<=[\w]{1})[\w-\._\+%]*(?=[\w]{1}@)|(?<=@[\w]{1})[\w-_\+%]*(?=\.)";
    if (string.IsNullOrWhiteSpace(email) || !email.Contains("@"))
      return "******";

    string[] parts = email.Split('@');
    if (parts[0].Length < 3)
    {
      return $"***@{parts[1]}";
    }
    return Regex.Replace(email, _MASK_PATTERN, m => new string('*', m.Length));
  }
}
