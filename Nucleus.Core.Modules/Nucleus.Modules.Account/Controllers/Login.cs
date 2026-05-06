using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Mail;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Configuration;
using Nucleus.Abstractions.Models.Mail;
using Nucleus.Abstractions.Models.Mail.Template;
using Nucleus.Extensions;
using Nucleus.Extensions.Logging;
using Nucleus.ViewFeatures;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Nucleus.Modules.Account.Controllers;

[Extension("Account")]
public class LoginController : Controller
{
  private Context Context { get; }
  private ILogger<LoginController> Logger { get; }
  private IUserManager UserManager { get; }
  private ISessionManager SessionManager { get; }
  private IPageManager PageManager { get; }
  private IPageModuleManager PageModuleManager { get; }
  private IMailClientFactory MailClientFactory { get; }
  private IMailTemplateManager MailTemplateManager { get; }
  private AuthenticationProtocols AuthenticationProtocols { get; }
  private IEnumerable<IMfaProvider> MfaProviders { get; }

  public LoginController(Context context, IEnumerable<IMfaProvider> mfaProviders, IMailClientFactory mailClientFactory, IMailTemplateManager mailTemplateManager, IUserManager userManager, ISessionManager sessionManager, IPageManager pageManager, IPageModuleManager pageModuleManager, IOptions<AuthenticationProtocols> authenticationProtocols, ILogger<LoginController> logger)
  {
    this.Context = context;
    this.MfaProviders = mfaProviders;
    this.MailClientFactory = mailClientFactory;
    this.MailTemplateManager = mailTemplateManager;
    this.Logger = logger;
    this.UserManager = userManager;
    this.PageManager = pageManager;
    this.PageModuleManager = pageModuleManager;
    this.SessionManager = sessionManager;
    this.AuthenticationProtocols = authenticationProtocols.Value;
  }

  [HttpGet]
  public ActionResult Index(string username, string returnUrl, Boolean preventAutomaticLogin, string token, string reason)
  {
    ViewModels.Login viewModel = BuildViewModel(returnUrl, preventAutomaticLogin);

    // allow username defaulting
    if (!String.IsNullOrEmpty(username) && String.IsNullOrEmpty(viewModel.Username))
    {
      viewModel.Username = username;
    }

    switch (reason)
    {
      case nameof(System.Net.HttpStatusCode.Forbidden):
        viewModel.Message = "Access was denied.  Your account is not authorized to use this system.";
        break;

      case nameof(System.Net.HttpStatusCode.Found):
        viewModel.Message = "Your settings have been updated.";
        break;

      default:
        viewModel.Message = "";
        break;
    }


    if (!String.IsNullOrEmpty(token) && viewModel.AllowPasswordReset)
    {
      return View("ResetPassword", new ViewModels.ResetPassword { UserName = username, PasswordResetToken = token });
    }
    else
    {
      return View("Login", viewModel);
    }
  }

  /// <summary>
  /// The Negotiate protocol doesn't work properly (the OnAuthenticated event is not called) when we return a Challenge result, it only
  /// works with an [Authorize(AuthenticationSchemes = NegotiateDefaults.AuthenticationScheme)] attribute, so we have to redirect here to 
  /// perform windows authentication.
  /// </summary>
  /// <param name="returnUrl"></param>
  /// <param name="loginRedirectUrl"></param>
  /// <returns></returns>
  [HttpGet]
  [HttpPost]
  [Authorize(AuthenticationSchemes = NegotiateDefaults.AuthenticationScheme)]
  public ActionResult Negotiate(string returnUrl)
  {
    // User.IsAuthenticated is guaranteed to be true because of the [Authorize] attribute.  We call .External to handle post-login redirect 
    return External(NegotiateDefaults.AuthenticationScheme, returnUrl);
  }

  [HttpGet]
  [HttpPost]
  public ActionResult External(string scheme, string returnUrl)
  {
    if (!User.Identity.IsAuthenticated)
    {
      if (scheme.Equals(NegotiateDefaults.AuthenticationScheme, StringComparison.OrdinalIgnoreCase))
      {
        // see comments on Negotiate for why we have to redirect for the Negotiate protocol rather than returning a challenge
        string location = Url.NucleusAction(nameof(Negotiate), "Login", "Account", new { returnUrl });

        if (IsCalledFromScript())
        {
          // if the request came from script, return an X-Location instead of a normal redirect, because browsers eat redirects, and the code in 
          // shared.js never sees them.
          //ControllerContext.HttpContext.Response.Headers.Add("X-Location", location);
          //return StatusCode((int)System.Net.HttpStatusCode.Found);
          return ControllerContext.HttpContext.NucleusRedirect(location);
        }
        else
        {
          // if the request is a regular GET, redirect normally
          return Redirect(location);
        }
      }
      else
      {
        return Challenge(scheme);
      }
    }
    else
    {
      if (!Url.IsLocalUrl(returnUrl)) returnUrl = "";
      string location = String.IsNullOrEmpty(returnUrl) ? Url.Content("~/").ToString() : Url.Content(returnUrl);

      if (IsCalledFromScript())
      {
        // if the request came from script, return an X-Location instead of a normal redirect, because browsers eat redirects, and the code in 
        // shared.js never sees them.
        //ControllerContext.HttpContext.Response.Headers.Add("X-Location", location);
        //return StatusCode((int)System.Net.HttpStatusCode.Found);
        return ControllerContext.HttpContext.NucleusRedirect(location);
      }
      else
      {
        // if the request is a regular GET, redirect normally
        return Redirect(location);
      }
    }
  }

  private Boolean IsCalledFromScript()
  {
    if (Microsoft.Net.Http.Headers.MediaTypeHeaderValue.TryParseList(ControllerContext.HttpContext.Request.Headers.Accept, out IList<Microsoft.Net.Http.Headers.MediaTypeHeaderValue> acceptHeader))
    {
      return acceptHeader.Where(value => value.MediaType.Value == "application/json").Any();
    }
    return false;
  }

  [HttpGet]
  public ActionResult Edit()
  {
    return View("Settings", BuildViewModel("", true));
  }

  [HttpPost]
  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.MODULE_EDIT_POLICY)]
  public ActionResult SaveSettings(ViewModels.Login viewModel)
  {
    viewModel.WriteSettings(this.Context.Module);

    this.PageModuleManager.SaveSettings(this.Context.Page, this.Context.Module);

    return Ok();
  }

  [HttpPost]
  public async Task<ActionResult> Login(ViewModels.Login viewModel)
  {
    User loginUser;

    viewModel.ReadSettings(this.Context.Module);
    
    if (!Url.IsLocalUrl(viewModel.ReturnUrl)) viewModel.ReturnUrl = "";

    loginUser = await this.UserManager.Get(this.Context.Site, viewModel.Username);

    if (loginUser == null)
    {
      // try system admin
      loginUser = await this.UserManager.GetSystemAdministrator(viewModel.Username);
    }

    if (loginUser == null)
    {
      await Task.Delay(TimeSpan.FromSeconds(10));
      return Json(new { Title = "Login", Message = "Invalid username or password.", Icon = "alert" });
    }
    else
    {
      if (!await this.UserManager.VerifyPassword(loginUser, viewModel.Password))
      {
        await Task.Delay(TimeSpan.FromSeconds(10));
        return Json(new { Title = "Login", Message = "Invalid username or password.", Icon = "alert" });
      }
      else
      {
        if (!loginUser.Approved)
        {
          return Json(new { Title = "Login", Message = "Your account has not been approved.", Icon = "warning" });
        }
        else if (!loginUser.Verified && !viewModel.ShowVerificationToken)
        {
          ModelState.Remove(nameof(ViewModels.Login.ShowVerificationToken));
          viewModel.ShowVerificationToken = true;
          return View(viewModel);
        }
        else
        {
          if (viewModel.ShowVerificationToken && viewModel.VerificationToken != null)
          {
            if (viewModel.VerificationToken == loginUser.Secrets.VerificationToken)
            {
              if (loginUser.Secrets.VerificationTokenExpiryDate < DateTime.UtcNow)
              {
                return Json(new { Title = "Login", Message = "Your verification token has expired. Contact the system administrator for help.", Icon = "error" });
              }
              else
              {
                // mark user as verified
                loginUser.Verified = true;
                await this.UserManager.Save(this.Context.Site, loginUser);
              }
            }
            else
            {
              await Task.Delay(TimeSpan.FromSeconds(10));
              return Json(new { Title = "Login", Message = "Invalid verification token.", Icon = "error" });
            }
          }

          this.Context.Site.MultifactorAuthenticationOption = Site.MultifactorAuthenticationOptions.Allow;
          if (this.Context.Site.MultifactorAuthenticationOption == Site.MultifactorAuthenticationOptions.Allow && !loginUser.IsSystemAdministrator)
          {
            UserMfaProviderConfiguration userProviderConfiguration = await this.GetUserMfaProviderConfiguration(loginUser);

            // for testing purposes, to disable MFA, uncomment the following line
            //userProviderConfiguration = null;

            if (userProviderConfiguration != null)
            {
              // display challenge
              UserSession otpSession = await this.SessionManager.CreateNew(this.Context.Site, loginUser, viewModel.AllowRememberMe && viewModel.RememberMe, ControllerContext.HttpContext.Connection.RemoteIpAddress);

              await this.SessionManager.Save(otpSession);

              IMfaProvider mfaProvider = this.MfaProviders
                .Where(provider => provider.GetType().ShortTypeName().Equals(userProviderConfiguration.ProviderTypeName))
                .FirstOrDefault();

              return View("MfaProviderChallenge", await mfaProvider.BeginChallenge(this.Context.Site, loginUser, otpSession.Id, userProviderConfiguration, viewModel.ReturnUrl));
            }
          }

          UserSession session = await this.SessionManager.CreateNew(this.Context.Site, loginUser, viewModel.AllowRememberMe && viewModel.RememberMe, ControllerContext.HttpContext.Connection.RemoteIpAddress);
          await this.SessionManager.SignIn(session, HttpContext, viewModel.ReturnUrl);

          string location = String.IsNullOrEmpty(viewModel.ReturnUrl) ? Url.Content("~/").ToString() : Url.Content(viewModel.ReturnUrl);
          return ControllerContext.HttpContext.NucleusRedirect(location);
        }
      }
    }
  }

  [HttpPost]
  public async Task<ActionResult> VerifyChalllenge(Nucleus.Abstractions.Authentication.MfaProviderChallenge viewModel, [FromForm] Guid sessionId)
  {
    UserSession session = await this.SessionManager.Get(sessionId);
    if (session == null)
    {
      return BadRequest();
    }

    User loginUser = await this.UserManager.Get(session.UserId);
    if (loginUser == null)
    {
      return BadRequest();
    }

    IMfaProvider mfaProvider = 
      this.MfaProviders
      .Where(provider => provider.GetType().ShortTypeName().Equals(viewModel.ProviderTypeName))
      .FirstOrDefault();

    UserMfaProviderConfiguration mfaConfiguration = await this.UserManager.GetUserMfaConfiguration(loginUser, viewModel.ConfigurationId);
    if (mfaConfiguration == null)
    {
      return BadRequest();
    }

    if (await mfaProvider.VerifyChallengeResponse(this.Context.Site, loginUser, viewModel, mfaConfiguration))
    {
      await this.SessionManager.SignIn(session, HttpContext, viewModel.ReturnUrl);

      string location = String.IsNullOrEmpty(viewModel.ReturnUrl) ? Url.Content("~/").ToString() : Url.Content(viewModel.ReturnUrl);
      return ControllerContext.HttpContext.NucleusRedirect(location);
    }
    else
    {
      return Json(new { Title = "Login", Message = "Invalid .", Icon = "warning" });      
    }
  }

  ////[HttpPost]
  ////public async Task<ActionResult> ConfirmChallenge(ViewModels.Login viewModel)
  ////{
  ////  User loginUser;
  ////  viewModel.ReadSettings(this.Context.Module);

  ////  loginUser = await this.UserManager.Get(this.Context.Site, viewModel.Username);

  ////  UserSession session = await this.SessionManager.CreateNew(this.Context.Site, loginUser, viewModel.AllowRememberMe && viewModel.RememberMe, ControllerContext.HttpContext.Connection.RemoteIpAddress);
  ////  await this.SessionManager.SignIn(session, HttpContext, viewModel.ReturnUrl);

  ////  string location = String.IsNullOrEmpty(viewModel.ReturnUrl) ? Url.Content("~/").ToString() : Url.Content(viewModel.ReturnUrl);
  ////  return ControllerContext.HttpContext.NucleusRedirect(location);
  ////}

  private async Task<UserMfaProviderConfiguration> GetUserMfaProviderConfiguration(User loginUser)
  {
    foreach(IMfaProvider mfaProvider in this.MfaProviders)
    {
      UserMfaProviderConfiguration mfaProviderConfiguration = await this.UserManager.GetVerifiedUserMfaConfigurationByProviderTypeName(loginUser, mfaProvider.GetType().ShortTypeName());
      if (mfaProviderConfiguration != null)
      {
        return mfaProviderConfiguration;
      }
    }

    return null;
  }


  [HttpPost]
  public async Task<ActionResult> ResendVerificationCode(ViewModels.Login viewModel)
  {
    if (!ModelState.IsValid)
    {
      return BadRequest(ModelState);
    }

    if (this.Context != null && this.Context.Site != null && !String.IsNullOrEmpty(viewModel.Username))
    {
      User user = await this.UserManager.Get(this.Context.Site, viewModel.Username);
      if (user == null)
      {
        Logger.LogWarning("User not found for username '{viewModel.Username}'.", viewModel.Username);
        await Task.Delay(TimeSpan.FromSeconds(10));
        ModelState.AddModelError<ViewModels.Login>(model => model.Username, "Invalid username.");
        return BadRequest(ModelState);
      }
      else
      {
        SiteTemplateSelections templateSelections = this.Context.Site.GetSiteTemplateSelections();

        if (templateSelections.WelcomeNewUserTemplateId.HasValue)
        {
          MailTemplate template = await this.MailTemplateManager.Get(templateSelections.WelcomeNewUserTemplateId.Value);
          string email = user.Profile.GetProperty(System.Security.Claims.ClaimTypes.Email)?.Value;
          if (template != null && email != null)
          {
            await this.UserManager.SetVerificationToken(user);
            await this.UserManager.Save(this.Context.Site, user);
            SitePages sitePages = this.Context.Site.GetSitePages();

            UserMailTemplateData args = new()
            {
              Site = this.Context.Site,
              User = user.GetCensored(),
              LoginPage = sitePages.LoginPageId.HasValue ? await this.PageManager.Get(sitePages.LoginPageId.Value) : null,
              PrivacyPage = sitePages.PrivacyPageId.HasValue ? await this.PageManager.Get(sitePages.PrivacyPageId.Value) : null,
              TermsPage = sitePages.TermsPageId.HasValue ? await this.PageManager.Get(sitePages.TermsPageId.Value) : null
            };

            Logger.LogTrace("Sending Welcome email '{emailTemplateName}' to user '{userid}'.", template.Name, user.Id);

            using (IMailClient mailClient = this.MailClientFactory.Create(this.Context.Site))
            {
              await mailClient.Send(template, args, email);
            }

            return Json(new { Title = "Re-send Verification Code", Message = "Your verification code has been sent.", Icon = "alert" });

          }
          else
          {
            Logger.LogTrace("Failed sending Welcome email '{emailTemplateName}' to user '{userid}'. Email address is not set or the site welcome new user template is invalid.", template?.Name, user.Id);
            return Json(new { Title = "Re-send Verification Code", Message = "Your verification code has not been sent. Please contact the site administrator for help.", Icon = "error" });
          }
        }
        else
        {
          Logger.LogTrace("Not sending Welcome email to user '{userid}' because no welcome email is configured for site '{siteId}'.", user.Id, this.Context.Site.Id);
          return Json(new { Title = "Re-send Verification Code", Message = "Your site administrator has not configured a welcome email template.  Please contact the site administrator for help.", Icon = "error" });
        }
      }
    }
    else
    {
      return BadRequest();
    }
  }

  public async Task<ActionResult> Logout(string returnUrl)
  {
    await this.SessionManager.SignOut(HttpContext);

    if (!Url.IsLocalUrl(returnUrl)) returnUrl = "";
    return Redirect(String.IsNullOrEmpty(returnUrl) ? "~/" : returnUrl);
  }

  private ViewModels.Login BuildViewModel(string returnUrl, Boolean preventAutomaticLogin)
  {
    ViewModels.Login viewModel = new();
    viewModel.ReadSettings(this.Context.Module);

    List<AuthenticationProtocol> enabledProtocols = this.AuthenticationProtocols
        .Where(protocol => protocol.Enabled)
        .ToList();

    // special check for linux - ignore the Negotiate protocol (don't display the "Windows Login" button) if the machine is not joined to a domain or the request Url does not have a domain
    if (OperatingSystem.IsLinux() && (!System.IO.File.Exists("/etc/krb5.keytab") || !Request.Host.Host.Contains('.')))
    {
      AuthenticationProtocol negotiateProtocol = enabledProtocols.Where(proto => proto.Scheme.Equals(NegotiateDefaults.AuthenticationScheme, StringComparison.OrdinalIgnoreCase)).FirstOrDefault();
      if (negotiateProtocol != null)
      {
        enabledProtocols.Remove(negotiateProtocol);
      }
    }

    List<AuthenticationProtocol> automaticProtocols = enabledProtocols
        .Where(protocol => protocol.AutomaticLogon)
        .ToList();

    if (!preventAutomaticLogin && automaticProtocols.Count == 1)
    {      
      viewModel.AutomaticAuthenticationUrl = Url.NucleusAction(nameof(this.External), "Login", "Account", new { scheme = automaticProtocols.First().Scheme, returnUrl = returnUrl });
    }

    if (enabledProtocols.Count == 1)
    {
      viewModel.ExternalAuthenticationUrl = Url.NucleusAction(nameof(this.External), "Login", "Account", new { scheme = enabledProtocols.First().Scheme, returnUrl = returnUrl });
      viewModel.ExternalAuthenticationCaption = enabledProtocols.First().FriendlyName;
    }
    else
    {
      viewModel.ExternalAuthenticationUrl = null;
    }   

    viewModel.ExternalAuthenticationProtocols = enabledProtocols;
    

    viewModel.ReturnUrl = returnUrl;
    return viewModel;
  }
}
