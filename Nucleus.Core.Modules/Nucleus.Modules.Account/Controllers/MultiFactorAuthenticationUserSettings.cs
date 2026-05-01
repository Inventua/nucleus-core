using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Mail;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Extensions.Authorization;
using Nucleus.Extensions.Logging;
using Nucleus.Modules.Account.MfaProviders.AuthenticatorApp.Models;
using Nucleus.ViewFeatures;
using ReverseMarkdown;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Nucleus.Modules.Account.Controllers;

[Extension("Account")]
public class MultiFactorAuthenticationUserSettingsController : Controller
{
  private Context Context { get; }
  private ILogger<LoginController> Logger { get; }
  private IUserManager UserManager { get; }
  private ISessionManager SessionManager { get; }
  private IPageManager PageManager { get; }
  private IListManager ListManager { get; }
  private ISiteManager SiteManager { get; }
  private IEnumerable<IMfaProvider> MfaProviders { get; }
  private IMailClientFactory MailClientFactory { get; }
  private IMailTemplateManager MailTemplateManager { get; }


  public MultiFactorAuthenticationUserSettingsController(Context context, IEnumerable<IMfaProvider> mfaProviders, IUserManager userManager, ISessionManager sessionManager, IPageManager pageManager, IListManager listManager, ISiteManager siteManager, IMailClientFactory mailClientFactory, IMailTemplateManager mailTemplateManager, ILogger<LoginController> Logger)
  {
    this.Context = context;
    this.MfaProviders = mfaProviders;
    this.UserManager = userManager;
    this.SessionManager = sessionManager;
    this.PageManager = pageManager;
    this.ListManager = listManager;
    this.SiteManager = siteManager;
    this.MailClientFactory = mailClientFactory;
    this.MailTemplateManager = mailTemplateManager;
    this.Logger = Logger;
  }

  [HttpPost]
  public async Task<ActionResult> AddUserMfaProviderConfiguration(string provider)
  {
    IMfaProvider mfaProvider = this.GetMfaProvider(provider);
    if (mfaProvider == null)
    {
      return BadRequest("Invalid provider.");
    }

    User loginUser = await this.UserManager.Get(this.Context.Site, HttpContext.User.GetUserId());

    UserMfaProviderConfiguration config = new();// await mfaProvider.CreateConfiguration(this.Context.Site, loginUser);
    MfaProviderUserSettings settings = await mfaProvider.CreateUserConfiguration(this.Context.Site, loginUser);
    settings.SetSettings(config);

    //await this.UserManager.SaveUserMfaConfiguration(loginUser, config);

    //return await mfaProvider.BeginAddUserConfiguration(this, this.Context.Site, loginUser, settings);
    return View("MfaProviderUserSettingsEditor", await mfaProvider.BeginAddUserConfiguration(this.Context.Site, loginUser, config));

  }

  [HttpPost]
  public async Task<ActionResult> EditMfaProviderConfiguration(Guid id, [FromForm] string returnUrl)
  {
    User loginUser = await this.UserManager.Get(this.Context.Site, HttpContext.User.GetUserId());

    UserMfaProviderConfiguration config = await this.UserManager.GetUserMfaConfiguration(loginUser, id);
    if (config == null)
    {
      return BadRequest("Invalid provider configuration.");
    }
    else
    {
      IMfaProvider mfaProvider = this.GetMfaProvider(config.ProviderTypeName);

      // AG TODO
      //config.Id
      //config.Name
      // change BeginEditUserConfiguration to return a view name and a viewmodel:IUserMfaProviderViewModel, then Html.Partial it?

      //MfaProviderUserSettingsEditor
      //return await mfaProvider.BeginEditUserConfiguration(this, this.Context.Site, loginUser, await mfaProvider.GetUserSettings(config));

      return View("MfaProviderUserSettingsEditor", await mfaProvider.BeginEditUserConfiguration(this.Context.Site, loginUser, config));
    }
  }

  [HttpPost]
  public async Task<ActionResult> ProcessRequest(Nucleus.Abstractions.Authentication.MfaProviderView viewModel) //, [FromForm(Name = nameof(ViewModels.UserProfile. ))] Dictionary<string, string> settings)
  {
    User loginUser = await this.UserManager.Get(User.GetUserId());
    if (loginUser == null)
    {
      return BadRequest();
    }

    UserMfaProviderConfiguration mfaConfiguration = await this.UserManager.GetUserMfaConfiguration(loginUser, viewModel.ConfigurationId);
    if (mfaConfiguration == null)
    {
      return BadRequest("Invalid provider configuration.");
    }
    else
    {
      IMfaProvider mfaProvider = this.GetMfaProvider(mfaConfiguration.ProviderTypeName);
      await mfaProvider.SendChallenge(this.Context.Site, loginUser, mfaConfiguration);

      ////if (mfaConfiguration.ProviderTypeName == "Nucleus.Modules.Account.MfaProviders.Email.EmailMfaProvider")
      ////{
      ////  emailAddress = Request.Form["EmailAddress"];
      ////}
      ////else
      ////{
      ////  emailAddress = loginUser.Profile.Where(profile => profile.UserProfileProperty.TypeUri == System.Security.Claims.ClaimTypes.Email).FirstOrDefault().Value;
      ////}

      ////  //Dictionary<string, string> args = new()
      ////  //{
      ////  //  { "email", emailAddress }
      ////  //};

      ////  //return await mfaProvider.ProcessRequest(this, this.Context.Site, loginUser, mfaConfiguration, args);
      ////string responseCode = await mfaProvider.GetResponse(this.Context.Site, await mfaProvider.GetUserSettings(mfaConfiguration));

      ////using (IMailClient client = this.MailClientFactory.Create(this.Context.Site))
      ////{
      ////  try
      ////  {
      ////    client.Site = this.Context.Site;
      ////    await client.Send(new Abstractions.Models.Mail.MailTemplate()
      ////    {
      ////      Subject = $"Your multi-factor sign in code to {this.Context.Site.Name} ",
      ////      Body = $"Your sign in code is \n\n" +
      ////      $"  {responseCode} \n\n" +
      ////      $"{User.Identity.Name}, use this code to complete your sign in.  If this wasn't you, please change your password."
      ////    },
      ////      new object(),
      ////      emailAddress);

      ////    //this.Logger.LogInformation("Test email sent to {EmailAddress}", viewModel.MailSettings.SendTestTo);
      ////  }
      ////  catch (Exception ex)
      ////  {
      ////    this.Logger.LogError(ex, "Error sending multi-factor authentication email.");
      ////    return BadRequest(ex.Message);
      ////  }
      ////}

      ////return Json(new { Title = "Test Email Settings", Message = $"A test email was sent successfully to '{emailAddress}'.", Icon = "alert" });
      return Ok();
    }

  }

  [HttpPost]
  //public async Task<ActionResult> SaveMfaSettings([FromForm] Guid mfaConfigurationId, [FromForm] string mfaProviderTypeName, [FromForm] string returnUrl) //[FromForm] string oneTimePassword,
  public async Task<ActionResult> SaveMfaProviderUserSettings(Nucleus.Abstractions.Authentication.MfaProviderView viewModel) 
  {
    User loginUser = await this.UserManager.Get(User.GetUserId());
    if (loginUser == null)
    {
      return BadRequest();
    }
    
    UserMfaProviderConfiguration mfaConfiguration = await this.UserManager.GetUserMfaConfiguration(loginUser, viewModel.ConfigurationId);
    IMfaProvider mfaProvider = this.GetMfaProvider(viewModel.ProviderTypeName);
    if (mfaConfiguration == null)
    {
      mfaConfiguration = new();// await mfaProvider.CreateConfiguration(this.Context.Site, loginUser);      
      mfaConfiguration.ProviderTypeName = viewModel.ProviderTypeName;      
    }

    mfaConfiguration.Name = viewModel.ConfigurationName;
    viewModel.ProviderUserSettings.SetSettings(mfaConfiguration);

    await this.UserManager.SaveUserMfaConfiguration(loginUser, mfaConfiguration);

    return Ok();
    //return View("UserProfile", await BuildUserProfileViewModel(viewModel.ReturnUrl));
    //return Ok();
    //if (await mfaProvider.VerifyResponse(this.Context.Site, oneTimePassword, mfaConfiguration))
    //{
    //  mfaConfiguration.Verified = true;
    //  await this.UserManager.SaveUserMfaConfiguration(loginUser, mfaConfiguration);

    //  //View("UserProfile", await BuildUserProfileViewModel(returnUrl));
    //  return Ok();
    //}
    //else
    //{
    //  ModelState.AddModelError("OneTimePassword", "Invalid one time password");
    //  return BadRequest(ModelState);
    //}
    //}
  }

  //[HttpPost]
  //public async Task<ActionResult> ResetMfaConfiguration(Guid mfaConfigurationId, string returnUrl)
  //{
  //  User loginUser = await this.UserManager.Get(User.GetUserId());
  //  if (loginUser == null)
  //  {
  //    return BadRequest();
  //  }

  //  UserMfaProviderConfiguration mfaConfiguration = await this.UserManager.GetUserMfaConfiguration(loginUser, mfaConfigurationId);
  //  if (mfaConfiguration == null)
  //  {
  //    return BadRequest("Invalid provider configuration.");
  //  }
  //  else
  //  {
  //    IMfaProvider mfaProvider = this.GetMfaProvider(mfaConfiguration.ProviderTypeName);

  //    // Update the secret key in the existing settings collection

  //    //mfaConfiguration.Settings
  //    //  .Where(setting => setting.SettingName == MfaProvider.MfaProviderSettingKeys.MFA_SETTING_ENCRYPTED_SECRET_KEY)
  //    //  .ToList()
  //    //  .ForEach(setting => setting.SettingValue = OtpNet.Base32Encoding.ToString(System.Text.Encoding.UTF8.GetBytes(Guid.NewGuid().ToString())));

  //    MfaProviderUserSettings settings = await mfaProvider.GetUserSettings(mfaConfiguration);

  //    ActionResult response = await mfaProvider.BeginResetUserConfiguration(this.Context.Site, loginUser, mfaConfiguration);

  //    settings.SetSettings(mfaConfiguration);

  //    await this.UserManager.SaveUserMfaConfiguration(loginUser, mfaConfiguration);

  //    return response;
  //  }
  //}

  [HttpPost]
  public async Task<ActionResult> RemoveMfaConfiguration(Guid mfaConfigurationId, string returnUrl, Boolean refresh)
  {
    User loginUser = await this.UserManager.Get(User.GetUserId());
    if (loginUser == null)
    {
      return BadRequest();
    }

    UserMfaProviderConfiguration userMfaProviderConfiguration = await this.UserManager.GetUserMfaConfiguration(loginUser, mfaConfigurationId);
    if (userMfaProviderConfiguration != null)
    {
      await this.UserManager.DeleteUserMfaConfiguration(loginUser, userMfaProviderConfiguration);
    }

    if (refresh)
    {
      return View("UserProfile", await BuildUserProfileViewModel(returnUrl));
    }
    else
    {
      return Ok();
    }
  }

  [HttpPost]
  public async Task<ActionResult> Verify(Nucleus.Abstractions.Authentication.MfaProviderView viewModel, [FromForm] string oneTimePassword)
  {
    User loginUser = await this.UserManager.Get(User.GetUserId());
    if (loginUser == null)
    {
      return BadRequest();
    }

    UserMfaProviderConfiguration mfaConfiguration = await this.UserManager.GetUserMfaConfiguration(loginUser, viewModel.ConfigurationId);

    IMfaProvider mfaProvider = this.GetMfaProvider(viewModel.ProviderTypeName);

    return View("MfaProviderUserSettingsEditor", await mfaProvider.VerifyResponse( this.Context.Site, loginUser, viewModel, mfaConfiguration));
  }

  private IMfaProvider GetMfaProvider(string providerTypeName)
  {
    return this.MfaProviders
      .Where(provider => provider.GetType().ShortTypeName().Equals(providerTypeName))
      .FirstOrDefault();
  }

  private async Task<ViewModels.UserProfile> BuildUserProfileViewModel(string returnUrl)
  {
    ViewModels.UserProfile viewModel = new()
    {
      User = await this.UserManager.Get(this.Context.Site, this.ControllerContext.HttpContext.User.GetUserId()),
      ReturnUrl = returnUrl
    };

    if (viewModel.User != null)
    {
      if (viewModel.User.Profile.Where(propertyValue => propertyValue.UserProfileProperty.DataType == UserProfileProperty.DataTypes.List).Any())
      {
        // Populate all lists.
        foreach (UserProfileValue item in viewModel.User.Profile.Where(value => value.UserProfileProperty.DataType == UserProfileProperty.DataTypes.List))
        {
          if (item.UserProfileProperty.ValuesListId != null)
          {
            var list = await this.ListManager.Get(item.UserProfileProperty.ValuesListId.Value);
            if (list != null)
            {
              viewModel.ValuesList.TryAdd(item.UserProfileProperty.Id, list);
            }
          }
        }
      }

      // user multi-factor authentication settings
      foreach (IMfaProvider provider in this.MfaProviders)
      {
        MfaProviderSiteSettings settings = await provider.GetSiteSettings(this.Context.Site);

        if (settings.Enabled)
        {
          viewModel.AvailableMfaProviders.Add(new(provider));
        }
      }

      foreach (UserMfaProviderConfiguration userMfaConfiguration in (await this.UserManager.ListUserMfaConfigurations(viewModel.User)))
      {
        viewModel.ActiveMfaProviders.Add(new(userMfaConfiguration));
      }
    }

    return viewModel;
  }
}


