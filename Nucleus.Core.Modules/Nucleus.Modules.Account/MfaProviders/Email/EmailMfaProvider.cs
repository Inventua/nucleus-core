using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Mail;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Modules.Account.MfaProviders.Email.Models;
using OtpNet;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;

namespace Nucleus.Modules.Account.MfaProviders.Email;

[DisplayName("Email Verification")]
[Description("Add an additional layer of security by leveraging multi-factor authentication via email.")]
public class EmailMfaProvider : IMfaProvider
{
  private const int MINIMUM_TIME_PERIOD = 300; // 5 minutes
  private const int MAXIMUM_TIME_PERIOD = 900; // 15 minutes

  //private const string MAIL_TEMPLATE_NAME = "MfaEmailVerification";

  private IMailTemplateManager MailTemplateManager { get; }
  private IMailClientFactory MailClientFactory { get; }
  private IUserManager UserManager { get; }
  private ISessionManager SessionManager { get; }

  public EmailMfaProvider(IMailTemplateManager mailTemplateManager, IMailClientFactory mailClientFactory, IUserManager userManager, ISessionManager sessionManager)
  {
    this.MailTemplateManager = mailTemplateManager;
    this.MailClientFactory = mailClientFactory;
    this.UserManager = userManager;
    this.SessionManager = sessionManager;
  }

  public string SiteSettingsView() => $"~/Extensions/Account/MfaProviders/Email/Views/SiteSettings.cshtml";

  public Task<MfaProviderSiteSettingsBase> CreateSiteSettings()
  {
    return Task.FromResult<MfaProviderSiteSettingsBase>(new SiteSettings());
  }

  public Task<MfaProviderUserSettingsBase> CreateUserSettings()
  {
    return Task.FromResult<MfaProviderUserSettingsBase>(new UserSettings());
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
      controller.View("~/Extensions/Account/MfaProviders/Email/Views/UserSettings.cshtml",
        new ViewModels.EmailSettings
        {
          MfaConfigurationId = (userMfaConfiguration?.Id) == null || (userMfaConfiguration?.Id) == Guid.Empty ? Guid.NewGuid() : userMfaConfiguration.Id,
          MfaProviderTypeName = this.GetType().FullName
        })
    );
  }

  public Task<ActionResult> BeginCompleteConfiguration(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaConfiguration)
  {
    return Task.FromResult<ActionResult>
    (
      controller.View("~/Extensions/Account/MfaProviders/Email/Views/UserSettings.cshtml",
        new ViewModels.EmailSettings
        {
          MfaConfigurationId = userMfaConfiguration.Id,
          IsVerified = userMfaConfiguration.Verified,
          Name = userMfaConfiguration.Name,
          EmailAddress = MfaProviderUserSettingsExtensions.GetUserSettingValue(userMfaConfiguration, "EmailAddress")
        })
    );
  }

  //public override Task<ActionResult> CompleteConfiguration(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaProviderConfiguration)
  //{

    
  //  return Task.FromResult(userMfaProviderConfiguration);

  //  //return Task.FromResult<ActionResult>
  //  //(
  //  //  controller.View("~/Extensions/Account/MfaProviders/Email/Views/Settings.cshtml",
  //  //    new ViewModels.EmailSettings
  //  //    {
  //  //      MfaConfigurationId = userMfaConfiguration.Id,
  //  //      Name = userMfaConfiguration.Name
  //  //      //EmailAddress = userMfaConfiguration.ema
  //  //      //EmailAddress = MfaProviderExtensions.GetMfaSettingValue(userMfaProviderConfiguration, UserSettings.SettingsKeys.MFA_SETTING_DIGITS)),

  //  //    })
  //  //);
  //}


  public Task<ActionResult> BeginResetConfiguration(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    return (Task<ActionResult>)Task.CompletedTask;
  }

  public async Task<ActionResult> BeginChallenge(Controller controller, Site site, User user, Guid sessionId, UserMfaProviderConfiguration userMfaProviderConfiguration, string returnUrl)
  {
    // Send OTP code to email
    await this.SendMail(site, userMfaProviderConfiguration, sessionId);

    return await Task.FromResult<ActionResult>
    (
      controller.View("~/Extensions/Account/MfaProviders/Email/Views/Challenge.cshtml",
        new ViewModels.EmailChallenge
        {
          SessionId = sessionId,
          ReturnUrl = returnUrl
        })
    );
  }

  public Task<ActionResult> VerifyResponse(Controller controller, Site site, string response, UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    ViewModels.EmailSettings viewModel = new();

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
      controller.View("~/Extensions/Account/MfaProviders/Email/Views/Settings.cshtml", viewModel)
    );
  }

  public Task<bool> VerifyResponse(Site site, string response, UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    throw new NotImplementedException();
    //return Task.FromResult<Boolean>(true);
  }

  public Task<UserMfaProviderConfiguration> ProcessRequest(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaConfiguration, Dictionary<string, string> requestArgs)
  {
    userMfaConfiguration.Name = requestArgs.TryGetValue("Name");

    UserSettings settings = new();
    settings.GetSettings(userMfaConfiguration);
    settings.EmailAddress = requestArgs.TryGetValue("EmailAddress");

    settings.SetSettings(userMfaConfiguration); 

    //userMfaConfiguration.Settings.Add(MfaProviderExtensions.AddMfaSetting("EmailAddress", requestArgs.TryGetValue("EmailAddress")));

    return Task.FromResult(userMfaConfiguration);
  }


  //MailTemplate template = await this.MailTemplateManager.Get(MAIL_TEMPLATE_NAME, site.Id);
  //SiteTemplateSelections templateSelections = site.GetSiteTemplateSelections();

  //if (templateSelections.MultifactorAuthenticationTemplateId.HasValue)
  //{
  //  MailTemplate template = await this.MailTemplateManager.Get(templateSelections.MultifactorAuthenticationTemplateId.Value);

  //  if (template != null && requestArgs.ContainsKey("email"))
  //  {
  //    Abstractions.Models.Mail.Template.UserMailTemplateData args = new()
  //    {
  //      Site = site,
  //      User = user.GetCensored(),
  //      VerificationCode = await this.GetResponse(userMfaConfiguration, Guid.NewGuid())
  //      //Url = GetLoginPageUri().ToString(),
  //      //LoginPage = sitePages.LoginPageId.HasValue ? await this.PageManager.Get(sitePages.LoginPageId.Value) : null,
  //      //PrivacyPage = sitePages.PrivacyPageId.HasValue ? await this.PageManager.Get(sitePages.PrivacyPageId.Value) : null,
  //      //TermsPage = sitePages.TermsPageId.HasValue ? await this.PageManager.Get(sitePages.TermsPageId.Value) : null
  //    };

  //    //Send the code to the specified email address
  //    using (IMailClient mailClient = this.MailClientFactory.Create(site))
  //    {

  //      await mailClient.Send(template, args, requestArgs["email"]);
  //    }
  //    //Json(new { Title = "Verify Code", Message = "A verify code email has been sent.", Icon = "alert" });
  //  }
  //}

  //Site site = this.Context.Site.CopyTo<Site>();
  //  site.SetMailClientType(viewModel.MailSettings.DefaultClientTypeName);

  //  IMailClient mailClient = this.MailClients
  //    .Where(mailClient => viewModel.MailSettings.DefaultClientTypeName != null && mailClient.GetType().FullName == viewModel.MailSettings.DefaultClientTypeName)
  //    .FirstOrDefault();

  //  if (mailClient != null)
  //  {
  //    mailClient.SetSettings(site, viewModel.MailSettings.Settings);
  //    // an existing connection string is not sent to the browser (we use a placeholder value) so we need to re-read it from settings
  //    viewModel.MailSettings.Settings = mailClient.GetSettings(site);
  //  }


  //  using (IMailClient client = this.MailClientFactory.Create(site))
  //  {
  //    try
  //    {
  //      client.Site = site;
  //      await client.Send(new Abstractions.Models.Mail.MailTemplate()
  //      {
  //        Subject = $"Email Configuration Test from {site.Name}, {DateTime.Now}",
  //        Body = $"This email was generated as a test by the user {User.Identity.Name} at {DateTime.Now}.  If you received it, then your site's email configuration is working correctly."
  //      },
  //        new object(),
  //        viewModel.MailSettings.SendTestTo);

  //      this.Logger.LogInformation("Test email sent to {EmailAddress}", viewModel.MailSettings.SendTestTo);
  //    }
  //    catch (Exception ex)
  //    {
  //      this.Logger.LogError(ex, "Error sending test email.");
  //      return BadRequest(ex.Message);
  //    }
  //  }

  //  return Json(new { Title = "Test Email Settings", Message = $"A test email was sent successfully to '{viewModel.MailSettings.SendTestTo}'.", Icon = "alert" });
  //}

  public Task<String> GetResponse(Site site, UserMfaProviderConfiguration userMfaProviderConfiguration) //, Guid sessionId)
  {
    UserSettings settings = new();
    settings.GetSettings(userMfaProviderConfiguration);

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


    ////string secretKey = MfaProviderExtensions.GetMfaSettingValue(userMfaProviderConfiguration, UserSettings.SettingsKeys.MFA_SETTING_ENCRYPTED_SECRET_KEY, OtpNet.Base32Encoding.ToString(System.Text.Encoding.UTF8.GetBytes(Guid.NewGuid().ToString())));
    ////string encryptionAlgorithm = MfaProviderExtensions.GetMfaSettingValue(userMfaProviderConfiguration, UserSettings.SettingsKeys.MFA_SETTING_ENCRYPTION_ALGORITHM, "SHA512");
    ////int totpDigits = MfaProviderExtensions.GetMfaSettingValue(userMfaProviderConfiguration, UserSettings.SettingsKeys.MFA_SETTING_DIGITS, 6);
    ////totpDigits = (totpDigits != 6 || totpDigits != 8) ? 6 : totpDigits;

    ////// Set default period to minimum period.
    ////int totpPeriod = MfaProviderExtensions.GetMfaSettingValue(userMfaProviderConfiguration, UserSettings.SettingsKeys.MFA_SETTING_PERIOD, MINIMUM_TIME_PERIOD);
    ////totpPeriod = (totpPeriod != MINIMUM_TIME_PERIOD || totpPeriod != MAXIMUM_TIME_PERIOD) ? MINIMUM_TIME_PERIOD : totpPeriod;

    ////int previousTimeStepDelay = site.GetMfaSiteSettingValue(UserSettings.SettingsKeys.MFA_SETTING_PREVIOUS_TIMESTEP_DELAY, 1);
    ////int futureTimeStepDelay = site.GetMfaSiteSettingValue(UserSettings.SettingsKeys.MFA_SETTING_FUTURE_TIMESTEP_DELAY, 5);

    ////userMfaProviderConfiguration.Settings.Add(MfaProviderExtensions.AddMfaSetting(UserSettings.SettingsKeys.MFA_SETTING_ENCRYPTED_SECRET_KEY, secretKey));
    ////userMfaProviderConfiguration.Settings.Add(MfaProviderExtensions.AddMfaSetting(UserSettings.SettingsKeys.MFA_SETTING_ENCRYPTION_ALGORITHM, encryptionAlgorithm));
    ////userMfaProviderConfiguration.Settings.Add(MfaProviderExtensions.AddMfaSetting(UserSettings.SettingsKeys.MFA_SETTING_DIGITS, totpDigits));
    ////userMfaProviderConfiguration.Settings.Add(MfaProviderExtensions.AddMfaSetting(UserSettings.SettingsKeys.MFA_SETTING_PERIOD, totpPeriod));

    ////userMfaProviderConfiguration.Settings.Add(MfaProviderExtensions.AddMfaSetting(UserSettings.SettingsKeys.MFA_SETTING_PREVIOUS_TIMESTEP_DELAY, previousTimeStepDelay));
    ////userMfaProviderConfiguration.Settings.Add(MfaProviderExtensions.AddMfaSetting(UserSettings.SettingsKeys.MFA_SETTING_FUTURE_TIMESTEP_DELAY, futureTimeStepDelay));

    return userMfaProviderConfiguration;
  }

  private async Task SendMail(Site site, UserMfaProviderConfiguration userMfaProviderConfiguration, Guid sessionId)
  {
    UserSession session = await this.SessionManager.Get(sessionId);
    if (session != null)
    {
      User user = await this.UserManager.Get(session.UserId);
      
      string emailAddress = MfaProviderUserSettingsExtensions.GetUserSettingValue(userMfaProviderConfiguration, "EmailAddress");
      string responseCode = await this.GetResponse(site, userMfaProviderConfiguration);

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
          //this.Logger.LogError(ex, "Error sending multi-factor authentication email.");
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
  private static Boolean VerifyTotp(Site site, string oneTimePassword, UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    UserSettings settings = new();
    settings.GetSettings(userMfaProviderConfiguration);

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

    //DateTime correctDatetime = MfaProviderExtensions.GetCorrectDateTime();
    //TimeCorrection correction = new OtpNet.TimeCorrection(correctDatetime);

    //Totp totp = new(secret, step: totpPeriod, mode: MfaProviderExtensions.GetOtpHashMode(algorithm), totpSize: totpDigits, timeCorrection: correction);
    Totp totp = new(secret, step: totpPeriod, mode: algorithm, totpSize: totpDigits);

    VerificationWindow window = new(previous: previousTimeStepDelay, future: futureTimeStepDelay);

#if DEBUG
    // Compute the current TOTP value
    //string result = totp.ComputeTotp();  // default to DateTime.UtcNow
    //string result1 = totp.ComputeTotp(correctDatetime);
#endif

    //Boolean verified = totp.VerifyTotp(oneTimePassword, out long timeWindow, window);

    // Currently not verifying. One time password and totp value not matching.
    return totp.VerifyTotp(oneTimePassword, out long timeWindowUsed, window);

  }

}
