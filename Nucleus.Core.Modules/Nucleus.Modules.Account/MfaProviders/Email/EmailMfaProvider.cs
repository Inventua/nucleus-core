using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Mail;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Modules.Account.MfaProviders.AuthenticatorApp.ViewModels;
using Nucleus.Modules.Account.MfaProviders.Email.Models;
using Nucleus.Modules.Account.MfaProviders.Email.ViewModels;
using OtpNet;
using ReverseMarkdown;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;

namespace Nucleus.Modules.Account.MfaProviders.Email;

[DisplayName("Email Verification")]
[Description("Add an additional layer of security by leveraging multi-factor authentication via email.")]
public class EmailMfaProvider : IMfaProvider
{  
  private IMailTemplateManager MailTemplateManager { get; }
  private IMailClientFactory MailClientFactory { get; }
  private IUserManager UserManager { get; }
  private ISessionManager SessionManager { get; }
  private ILogger Logger { get; }

  public EmailMfaProvider(IMailTemplateManager mailTemplateManager, IMailClientFactory mailClientFactory, IUserManager userManager, ISessionManager sessionManager, ILogger<EmailMfaProvider> logger)
  {
    this.MailTemplateManager = mailTemplateManager;
    this.MailClientFactory = mailClientFactory;
    this.UserManager = userManager;
    this.SessionManager = sessionManager;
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

  public Task<MfaProviderUserSettings> CreateUserConfiguration(Site site, User user)
  {
    UserSettings settings = new();
    //UserMfaProviderConfiguration userMfaProviderConfiguration = new()
    //{
    //  ProviderTypeName = this.GetType().ShortTypeName()
    //};

    return Task.FromResult((MfaProviderUserSettings)settings);
  }

  public async Task<MfaProviderView> BeginAddUserConfiguration(Site site, User user, UserMfaProviderConfiguration config)
  {
    return await BuildViewModel("~/Extensions/Account/MfaProviders/Email/Views/UserSettings.cshtml", site, user, config);

    //return 
    //(
    //  controller.View
    //  (
    //    "~/Extensions/Account/MfaProviders/Email/Views/UserSettings.cshtml",
    //    await BuildViewModel(site, user, userSettings)
    //  )
    //);
  }

  public async Task<MfaProviderView> BeginEditUserConfiguration(Site site, User user, UserMfaProviderConfiguration config)
  {
    return await BuildViewModel("~/Extensions/Account/MfaProviders/Email/Views/UserSettings.cshtml", site, user, config);
    //return 
    //(
    //  controller.View
    //  (
    //    "~/Extensions/Account/MfaProviders/Email/Views/UserSettings.cshtml",
    //    await BuildViewModel(site, user, userSettings)
    //  )
    //);
  }


  public Task<MfaProviderView> BeginResetUserConfiguration(Site site, User user, UserMfaProviderConfiguration config)
  {
    return (Task<MfaProviderView>)Task.CompletedTask;
  }

  public async Task<MfaProviderView> BeginChallenge(Site site, User user, Guid sessionId, UserMfaProviderConfiguration config, string returnUrl)
  {
    UserSettings userSettings = (UserSettings)await this.GetUserSettings(config);

    // Send OTP code to email
    await this.SendMail(site, (UserSettings)userSettings, sessionId);

    return new AuthenticatorAppChallenge
    {
      ViewName = "~/Extensions/Account/MfaProviders/Email/Views/Challenge.cshtml",

      ConfigurationId = config.Id,
      ConfigurationName = config.Name,
      ProviderTypeName = this.GetType().ShortTypeName(),
      ProviderUserSettings = userSettings,
      ProviderUserSettingsTypeName = userSettings?.GetType().ShortTypeName(),

      SessionId = sessionId,
      ReturnUrl = returnUrl
    };
    
    //return await Task.FromResult<ActionResult>
    //(
    //  controller.View("~/Extensions/Account/MfaProviders/Email/Views/Challenge.cshtml",
    //    new ViewModels.EmailChallenge
    //    {
    //      SessionId = sessionId,
    //      ReturnUrl = returnUrl
    //    })
    //);
  }

  public async Task<MfaProviderView> VerifyResponse(Site site, User user, MfaProviderView response, UserMfaProviderConfiguration config)
  {
    string message;
    UserSettings userSettings = (UserSettings) await this.GetUserSettings(config);

    if (VerifyTotp(site, ((EmailChallenge)response).OneTimePassword, userSettings))
    {
      message = "Your account was verified successfully.";
    }
    else
    {
      message = "The one-time password you entered is invalid. Please try again.";
    }

    return new EmailSettings
    {
      ViewName = "~/Extensions/Account/MfaProviders/Email/Views/Challenge.cshtml",

      ConfigurationId = config.Id,
      ConfigurationName = config.Name,
      ProviderTypeName = this.GetType().ShortTypeName(),
      ProviderUserSettings = userSettings,
      ProviderUserSettingsTypeName = userSettings?.GetType().ShortTypeName(),

      VerificationStatusMessage = message
    };

    //return Task.FromResult<ActionResult>
    //(
    //  controller.View("~/Extensions/Account/MfaProviders/Email/Views/Settings.cshtml", viewModel)
    //);
  }

  public Task<bool> VerifyResponse(Site site, string response, MfaProviderUserSettings userSettings)
  {
    throw new NotImplementedException();
    //return Task.FromResult<Boolean>(true);
  }

  public async Task<Boolean> SendChallenge(Site site, User user, UserMfaProviderConfiguration config)
  {
    UserSettings userSettings = (UserSettings) await this.GetUserSettings(config);

    ////settings.Name = requestArgs.TryGetValue("Name");
    //settings.EmailAddress = userSettings.EmailAddress; // requestArgs.TryGetValue("EmailAddress");

    //settings.SetSettings(userMfaConfiguration); 

    //userMfaConfiguration.Settings.Add(MfaProviderExtensions.AddMfaSetting("EmailAddress", requestArgs.TryGetValue("EmailAddress")));

    //return Task.FromResult(userSettings);// Task.FromResult(userMfaConfiguration);
    return false;
  }


  public Task<String> GetResponse(Site site, MfaProviderUserSettings userSettings) 
  {
    UserSettings settings = (UserSettings)userSettings;

    return Task.FromResult
    (
      GetTotp
      (
        settings.EncryptedSecretKey,
        settings.Algorithm,
        settings.Digits,
        settings.Period,
        settings.PreviousTimeStepDelay,
        settings.FutureTimeStepDelay
      )
    );
  }

  private static string GetTotp(string secretKey, OtpHashMode algorithm, int totpDigits, int totpPeriod, int previousTimeStepDelay, int futureTimeStepDelay)
  {
    byte[] secret = Base32Encoding.ToBytes(secretKey);

    Totp totp = new(secret, step: totpPeriod, mode: algorithm, totpSize: totpDigits);
    VerificationWindow window = new(previous: previousTimeStepDelay, future: futureTimeStepDelay);

    // Compute the current TOTP value
    return totp.ComputeTotp(); // Defaults to DateTime.UtcNow
  }



  private async Task<ViewModels.EmailSettings> BuildViewModel(string viewName, Site site, User user, UserMfaProviderConfiguration config)
  {
    SiteSettings siteSettings = (SiteSettings)await this.GetSiteSettings(site);
    UserSettings userSettings = (UserSettings)await GetUserSettings(config);

    return new ViewModels.EmailSettings
    {
      ViewName = viewName,

      ConfigurationId = config.Id,
      ConfigurationName = config.Name,
      ProviderTypeName = this.GetType().ShortTypeName(),
      ProviderUserSettings = userSettings,
      ProviderUserSettingsTypeName = userSettings?.GetType().ShortTypeName(),

      VerificationCodeLength = siteSettings.Digits,
      EmailAddress=((UserSettings)userSettings).EmailAddress
    };
  }

  private async Task SendMail(Site site, UserSettings settings, Guid sessionId)
  {
    UserSession session = await this.SessionManager.Get(sessionId);
    if (session != null)
    {
      User user = await this.UserManager.Get(session.UserId);
      
      string emailAddress =settings.EmailAddress;
      string responseCode = await this.GetResponse(site, settings);

      using (IMailClient client = this.MailClientFactory.Create(site))
      {
        try
        {
          client.Site = site;
          await client.Send(new Abstractions.Models.Mail.MailTemplate()
          {
            Subject = $"Your multi-factor sign in code to {site.Name} ",
            Body = $"Your sign in code is \n\n" +
            $"  {responseCode} \n\n" +
            $"{user.UserName}, use this code to complete your sign in.  If this wasn't you, please change your password."
          },
            new object(),
            emailAddress);

          //this.Logger.LogInformation("Test email sent to {EmailAddress}", viewModel.MailSettings.SendTestTo);
        }
        catch (Exception ex)
        {
          this.Logger.LogError(ex, "Error sending multi-factor authentication email.");
          throw;
          //return BadRequest(ex.Message);

        }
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
    return VerifyTOTP
    (
      oneTimePassword,
      settings.EncryptedSecretKey,
      settings.Algorithm,
      settings.Digits,
      settings.Period,
      settings.PreviousTimeStepDelay,
      settings.FutureTimeStepDelay
    );
  }


  private static Boolean VerifyTOTP(string oneTimePassword, string secretKey, OtpHashMode algorithm, int totpDigits, int totpPeriod, int previousTimeStepDelay, int futureTimeStepDelay)
  {
    byte[] secret = Base32Encoding.ToBytes(secretKey);

    Totp totp = new(secret, step: totpPeriod, mode: algorithm, totpSize: totpDigits);

    VerificationWindow window = new(previous: previousTimeStepDelay, future: futureTimeStepDelay);

    //Boolean verified = totp.VerifyTotp(oneTimePassword, out long timeWindow, window);

    // Currently not verifying. One time password and totp value not matching.
    return totp.VerifyTotp(oneTimePassword, out long timeWindowUsed, window);
  }
}
