using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Mail;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Extensions.Authorization;
using System.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Reflection;

namespace Nucleus.Modules.Account.Controllers;

[Extension("Account")]
public class MultiFactorAuthenticationUserSettingsController : Controller
{
  private Context Context { get; }
  private ILogger<LoginController> Logger { get; }
  private IUserManager UserManager { get; }
  private ISessionManager SessionManager { get; }
  private IEnumerable<IMfaProvider> MfaProviders { get; }

  private IListManager ListManager { get; }

  public MultiFactorAuthenticationUserSettingsController(Context context, IEnumerable<IMfaProvider> mfaProviders, IUserManager userManager, ISessionManager sessionManager, IListManager listManager, ILogger<LoginController> Logger)
  {
    this.Context = context;
    this.MfaProviders = mfaProviders;
    this.UserManager = userManager;
    this.SessionManager = sessionManager;
    this.ListManager = listManager;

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

    return View("MfaProviderUserSettings", await mfaProvider.BeginAddUserConfiguration(this.Context.Site, loginUser, config));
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
           
      return View("MfaProviderUserSettings", await mfaProvider.BeginEditUserConfiguration(this.Context.Site, loginUser, config));
    }
  }

  /// <summary>
  /// Call the Mfa provider to send the one-time code to the user. This action is used when setting up an MFA provider.
  /// </summary>
  /// <param name="viewModel"></param>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> SendChallengeData(Nucleus.Abstractions.Authentication.MfaProviderView viewModel) 
  {
    IMfaProvider mfaProvider = this.GetMfaProvider(viewModel.ProviderTypeName);

    User loginUser = await this.UserManager.Get(User.GetUserId());
    if (loginUser == null)
    {
      return BadRequest();
    }

    UserMfaProviderConfiguration mfaConfiguration = await this.UserManager.GetUserMfaConfiguration(loginUser, viewModel.ConfigurationId);
    if (mfaConfiguration == null)
    {
      mfaConfiguration = new();
      mfaConfiguration.ProviderTypeName = viewModel.ProviderTypeName;
    }

    // set name from on-screen entry in case it is used in the mail template
    mfaConfiguration.Name = viewModel.ConfigurationName;

    // retrieve provider-specific settings
    await mfaProvider.SetUserSettings(this.Context.Site, loginUser, viewModel, mfaConfiguration);

    if (await mfaProvider.SendChallengeData(this.Context.Site, loginUser, mfaConfiguration))
    {
      MfaProviderView response = await mfaProvider.BeginEditUserConfiguration(this.Context.Site, loginUser, mfaConfiguration);
      response.Message= "An email with your one-time password has been sent. Please check your email, enter the one-time password and click the 'Verify' button to verify your configuration.";
      return View("MfaProviderUserSettings", response);
    }
    else
    {
      return BadRequest("Failed to send challenge data.");
    }
  }

  [HttpPost]
  public async Task<ActionResult> SaveMfaProviderUserSettings(Nucleus.Abstractions.Authentication.MfaProviderView viewModel) 
  {
    User loginUser = await this.UserManager.Get(User.GetUserId());
    if (loginUser == null)
    {
      return BadRequest();
    }

    IMfaProvider mfaProvider = this.GetMfaProvider(viewModel.ProviderTypeName);    

    UserMfaProviderConfiguration mfaConfiguration = await this.UserManager.GetUserMfaConfiguration(loginUser, viewModel.ConfigurationId);
    if (mfaConfiguration == null)
    {
      mfaConfiguration = new();        
      mfaConfiguration.ProviderTypeName = viewModel.ProviderTypeName;      
    }

    // fill in provider-specific settings
    await mfaProvider.SetUserSettings(this.Context.Site, loginUser, viewModel, mfaConfiguration);

    await SaveMfaConfiguration(viewModel, loginUser, mfaConfiguration);

    return Ok();
  }

  private async Task SaveMfaConfiguration(MfaProviderView viewModel, User loginUser, UserMfaProviderConfiguration mfaConfiguration)
  {
    mfaConfiguration.Name = viewModel.ConfigurationName;

    await this.UserManager.SaveUserMfaConfiguration(loginUser, mfaConfiguration);

    // if the user doesn't have a default MFA config, or the default config ID is for a config that has been removed, set the user's 
    // default MFA config to the ID of the config that is being saved
    if (!loginUser.DefaultMfaConfigurationId.HasValue || !loginUser.MfaProviderConfigurations.Any(config=>config.Id == loginUser.DefaultMfaConfigurationId))
    {
      loginUser.DefaultMfaConfigurationId = mfaConfiguration.Id;
      await this.UserManager.Save(this.Context.Site, loginUser);
    }
  }

  [HttpPost]
  public async Task<ActionResult> ResetMfaConfiguration(Guid id)
  {
    User loginUser = await this.UserManager.Get(User.GetUserId());
    if (loginUser == null)
    {
      return BadRequest();
    }

    UserMfaProviderConfiguration config = await this.UserManager.GetUserMfaConfiguration(loginUser, id);
    if (config == null)
    {
      return BadRequest();
    }
    else
    {
      ModelState.Clear();

      IMfaProvider mfaProvider = this.GetMfaProvider(config.ProviderTypeName);
      // reset verification so user can verify again with a new one-time-password after resetting the configuration.
      config.Verified = false; 
      return View("MfaProviderUserSettings", await mfaProvider.BeginResetUserConfiguration(this.Context.Site, loginUser, config));
    }
  }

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
  public async Task<ActionResult> VerifySetupChallenge(Nucleus.Abstractions.Authentication.MfaProviderView viewModel)
  {
    User loginUser = await this.UserManager.Get(User.GetUserId());
    if (loginUser == null)
    {
      return BadRequest();
    }

    IMfaProvider mfaProvider = this.GetMfaProvider(viewModel.ProviderTypeName);

    UserMfaProviderConfiguration mfaConfiguration = await this.UserManager.GetUserMfaConfiguration(loginUser, viewModel.ConfigurationId);
    if (mfaConfiguration == null)
    {
      mfaConfiguration = new();          
      mfaConfiguration.ProviderTypeName = viewModel.ProviderTypeName;
    }
        
    mfaConfiguration.Name = viewModel.ConfigurationName;

    // fill in provider-specific settings from the user interface before calling VerifyConfigurationResponse so that any changed settings are 
    // in effect during verification
    await mfaProvider.SetUserSettings(this.Context.Site, loginUser, viewModel, mfaConfiguration);

    MfaProviderView response = await mfaProvider.VerifyConfigurationResponse(this.Context.Site, loginUser, viewModel, mfaConfiguration);

    if (mfaConfiguration.Verified)
    {
      // the "save settings" button is only available after the one-time-password has been verified
      mfaConfiguration.Verified = true;
      
      await SaveMfaConfiguration(viewModel, loginUser, mfaConfiguration);

      // save & close the dialog automatically
      return Ok();
    }
    else
    {
      return View("MfaProviderUserSettings", response);
    }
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
          viewModel.AvailableMfaProviders.Add(new() 
          { 
            ProviderTypeName = provider.GetType().ShortTypeName(),
            DisplayName = provider.GetType().GetFriendlyName(),
            Description = provider.GetType().GetCustomAttributes<DescriptionAttribute>().FirstOrDefault()?.Description,
            Enabled = settings.Enabled,
            Enforced = settings.Enforced
          });
        }
      }

      foreach (UserMfaProviderConfiguration userMfaConfiguration in (await this.UserManager.ListUserMfaConfigurations(viewModel.User)))
      {
        viewModel.ActiveMfaProviders.Add(new() 
        {          
          Configuration = userMfaConfiguration,
          DisplayName = Type.GetType(userMfaConfiguration.ProviderTypeName).GetFriendlyName(),
          ProviderDescription = Type.GetType(userMfaConfiguration.ProviderTypeName).GetCustomAttributes<DescriptionAttribute>().FirstOrDefault()?.Description
        });
      }
    }

    return viewModel;
  }
}


