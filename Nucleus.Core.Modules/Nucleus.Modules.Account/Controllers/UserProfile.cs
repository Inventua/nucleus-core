using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Extensions.Authorization;
using Nucleus.Modules.Account.ViewModels;
using Nucleus.ViewFeatures;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace Nucleus.Modules.Account.Controllers;

[Extension("Account")]
public class UserProfileController : Controller
{
  private Context Context { get; }

  private IUserManager UserManager { get; }

  private IListManager ListManager { get; }

  private ISiteManager SiteManager { get; }

  private IEnumerable<IMfaProvider> MfaProviders { get; }
  private ILogger Logger { get; }

  public UserProfileController(Context context, IEnumerable<IMfaProvider> mfaProviders, IUserManager userManager, IListManager listManager, ISiteManager siteManager, ILogger<UserProfileController> logger)
  {
    this.Context = context;
    this.MfaProviders = mfaProviders;
    this.UserManager = userManager;

    this.ListManager = listManager;
    this.SiteManager = siteManager;

    this.Logger = logger;
  }

  [HttpGet]
  public async Task<ActionResult> Index(string returnUrl, string selectTabIndex)
  {
    return View("UserProfile", await BuildUserProfileViewModel(returnUrl, selectTabIndex));
  }

  [HttpGet]
  public async Task<ActionResult> RefreshMfaProviders(ViewModels.UserProfile viewModel)
  {
    ModelState.Clear();
    return View("_UserMfaProviders", await BuildUserProfileViewModel(viewModel));
  }

  [HttpGet]
  public ActionResult Edit()
  {
    return View("UserProfileSettings", new ViewModels.UserProfile());
  }

  [HttpPost]
  public async Task<ActionResult> SaveAccountSettings(ViewModels.UserProfile viewModel)
  {
    this.ControllerContext.ModelState.Remove($"{nameof(ViewModels.UserProfile.User)}.{nameof(ViewModels.UserProfile.User.UserName)}");
    this.ControllerContext.ModelState.RemovePrefix($"{nameof(ViewModels.UserProfile.User)}.{nameof(ViewModels.UserProfile.User.Profile)}");

    // repopulate user profile properties from the database.
    foreach (UserProfileValue profileValue in viewModel.User.Profile)
    {
      profileValue.UserProfileProperty = await this.SiteManager.GetUserProfileProperty(profileValue.UserProfileProperty.Id);
    }

    // validate user input.
    viewModel.Validate(this.ModelState, this.Logger);

    if (!ControllerContext.ModelState.IsValid)
    {
      return BadRequest(ControllerContext.ModelState);
    }

    if (viewModel.User.Id != ControllerContext.HttpContext.User.GetUserId())
    {
      return BadRequest();
    }

    User existing = await this.UserManager.Get(this.Context.Site, HttpContext.User.GetUserId());

    // copy profile and Mfa default to the existing record & save rather than saving viewModel.User so we don't update anything that
    // the user profile screen isn't supposed to update.
    existing.Profile = viewModel.User.Profile;
    existing.DefaultMfaConfigurationId = viewModel.User.DefaultMfaConfigurationId;

    if (existing.IsSystemAdministrator)
    {
      await this.UserManager.SaveSystemAdministrator(existing);
    }
    else
    {
      await this.UserManager.Save(this.Context.Site, existing);
    }

    if (!Url.IsLocalUrl(viewModel.ReturnUrl)) viewModel.ReturnUrl = "";
    string location = String.IsNullOrEmpty(viewModel.ReturnUrl) ? Url.Content("~/") : viewModel.ReturnUrl;
    return ControllerContext.HttpContext.NucleusRedirect(location);
  }

  private async Task<ViewModels.UserProfile> BuildUserProfileViewModel(ViewModels.UserProfile viewModel)
  {
    // user multi-factor authentication settings      
    viewModel.AvailableMfaProviders = await GetAvailableProviders();

    viewModel.User = await this.UserManager.Get(this.Context.Site, this.ControllerContext.HttpContext.User.GetUserId());

    viewModel.ActiveMfaProviders = await GetActiveProviders(viewModel.User);
    viewModel.IsMfaConfigurationRequired = viewModel.User.IsMfaConfigurationRequired(this.Context.Site, this.MfaProviders);

    return viewModel;
  }

  private async Task<ViewModels.UserProfile> BuildUserProfileViewModel(string returnUrl, string selectTabIndex)
  {
    ViewModels.UserProfile viewModel = new()
    {
      User = await this.UserManager.Get(this.Context.Site, this.ControllerContext.HttpContext.User.GetUserId()),
      ReturnUrl = returnUrl,
      SelectTabIndex = selectTabIndex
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
      viewModel.AvailableMfaProviders = await GetAvailableProviders();
      viewModel.ActiveMfaProviders = await GetActiveProviders(viewModel.User);

      viewModel.IsMfaConfigurationRequired = viewModel.User.IsMfaConfigurationRequired(this.Context.Site, this.MfaProviders);
    }

    return viewModel;
  }   

  /// <summary>
  /// Return the Mfa provider with the specified type name. 
  /// </summary>
  /// <param name="providerTypeName"></param>
  /// <returns></returns>
  /// <remarks>
  /// This method can return null if a provider with the specified type name is not found. 
  /// </remarks>
  private IMfaProvider GetMfaProvider(string providerTypeName)
  {
    return this.MfaProviders
      .Where(provider => provider.GetType().ShortTypeName().Equals(providerTypeName))
      .FirstOrDefault();
  }

  private async Task<List<ViewModels.UserProfile.ActiveMfaProvider>> GetActiveProviders(User loginUser)
  {
    List<ViewModels.UserProfile.ActiveMfaProvider> result = [];
    foreach (UserMfaProviderConfiguration userMfaConfiguration in (await this.UserManager.ListUserMfaConfigurations(loginUser)))
    {
      result.Add(new()
      {
        Configuration = userMfaConfiguration,
        DisplayName = Type.GetType(userMfaConfiguration.ProviderTypeName).GetFriendlyName(),
        ProviderDescription = Type.GetType(userMfaConfiguration.ProviderTypeName).GetCustomAttributes<DescriptionAttribute>().FirstOrDefault()?.Description     
      });
    }

    return result;
  }

  private async Task<List<ViewModels.UserProfile.AvailableMfaProvider>> GetAvailableProviders()
  {
    List<ViewModels.UserProfile.AvailableMfaProvider> result = [];

    foreach (IMfaProvider provider in this.MfaProviders)
    {
      MfaProviderSiteSettings settings = await provider.GetSiteSettings(this.Context.Site);

      if (settings.Enabled)
      {
        result.Add(new()
        {
          ProviderTypeName = provider.GetType().ShortTypeName(),
          DisplayName = provider.GetType().GetFriendlyName(),
          Description = provider.GetType().GetCustomAttributes<DescriptionAttribute>().FirstOrDefault()?.Description,
          Enabled = settings.Enabled,
          Enforced = settings.Enforced
        });
      }
    }

    return result;
  }
}